using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Quest.Common.Abstractions;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Dtos;
using Quest.Domain.Exceptions;
using Quest.Domain.Security;
using Quest.Domain.Services;
using Quest.VkBot.Configuration;
using Quest.VkBot.Contracts;
using Quest.VkBot.Keyboards;
using Quest.VkBot.Services;
using Quest.VkBot.State;
using RoleNames = Quest.Domain.Security.RoleNames;

namespace Quest.VkBot.Handlers;

/// <summary>Центральный обработчик диалога VK-бота: детерминированный конечный автомат состояний.
/// Обрабатывает /start, PIN-проверку с блокировкой, выбор роли и меню трёх ролей сотрудника.
/// Навигация всегда по JSON payload кнопки; роли повторно проверяются через сервисы (defense in depth).</summary>
public sealed class BotUpdateHandler(
    QuestContext db,
    IBotConversationStore store,
    IVkMessagesClient messages,
    IOptions<VkBotOptions> options,
    IPinVerifier pinVerifier,
    IClock clock,
    IStaffAccessService staffAccess,
    IStaffRegistrationService staffRegistration,
    IStaffAdministrationService staffAdministration,
    IActivityAdministrationService activityAdministration,
    IStockAdministrationService stockAdministration,
    IIssuanceAdministrationService issuanceAdministration,
    IPlayerAdministrationService playerAdministration,
    IReportService reportService,
    IIssuanceService issuanceService,
    ILogger<BotUpdateHandler> logger) : IBotUpdateHandler
{
    private static readonly int[] _staffRoleIds = [RoleIds.ZoneStaff, RoleIds.IssuanceStaff, RoleIds.Administrator];
    private const int MaxPinAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public async Task HandleAsync(VkCallbackEvent update, CancellationToken ct = default)
    {
        long? senderId;
        string? text;
        try
        {
            senderId = BotMessageParser.GetSenderId(update.Object);
            text = BotMessageParser.GetText(update.Object);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "VK bot: failed to parse message, ignoring.");
            return;
        }

        if (senderId is not { } vkUserId || vkUserId <= 0)
        {
            logger.LogWarning("VK bot: message without sender id, ignoring.");
            return;
        }

        BotConversation? conversation;
        try
        {
            conversation = await store.GetAsync(vkUserId, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "VK bot: failed to load conversation for {VkUserId}.", vkUserId);
            return;
        }

        var state = conversation?.State ?? BotConversationState.None;
        var ctx = ConversationContext.Deserialize(conversation?.ContextJson);

        // Если есть payload кнопки — обрабатываем действие и завершаем обработку события.
        using var payload = BotMessageParser.GetPayload(update.Object);
        if (payload is not null)
        {
            var action = BotAction.Parse(payload);
            if (action is not null)
            {
                await SafeAsync(vkUserId, () => HandleActionAsync(vkUserId, state, ctx, action, ct), ct);
                return;
            }
        }

        var command = text?.Trim() ?? string.Empty;

        // /start или любое сообщение при State==None.
        if (state == BotConversationState.None || command.Equals("/start", StringComparison.OrdinalIgnoreCase))
        {
            await SafeAsync(vkUserId, () => RunStartFlowAsync(vkUserId, ct), ct);
            return;
        }

        if (string.IsNullOrWhiteSpace(command))
        {
            return;
        }

        await SafeAsync(vkUserId, () => HandlePlainTextAsync(vkUserId, state, ctx, command, ct), ct);
    }

    // =====================================================================================
    // Обработка действий по payload
    // =====================================================================================

    private async Task HandleActionAsync(long vkUserId, BotConversationState state, ContextModel ctx, BotAction action, CancellationToken ct)
    {
        switch (action.Name)
        {
            case BotActions.SelectRole:
                await HandleSelectRoleAsync(vkUserId, action.RoleId ?? 0, ct);
                break;

            case BotActions.StaffStart:
                await ShowRoleMenuAsync(vkUserId, ct);
                break;

            case BotActions.ZoneQrCodes:
                await HandleZoneQrCodesAsync(vkUserId, ct);
                break;

            case BotActions.ZoneMyRole:
            case BotActions.CommonMyRole:
                await SendMyRoleAsync(vkUserId, ct);
                break;

            case BotActions.IssuanceCheck:
                await messages.SendTextAsync(vkUserId, "Отправьте код брони или откройте ссылку из QR участника.", null, ct);
                await store.SetStateAsync(vkUserId, BotConversationState.WaitingForBookingCode, null, ct);
                break;

            case BotActions.IssuanceConfirm:
                await SendIssueConfirmAsync(vkUserId, action.BookingCode, ct);
                break;

            case BotActions.IssuanceConfirmYes:
                await HandleIssueConfirmYesAsync(vkUserId, action.BookingCode, ct);
                break;

            case BotActions.IssuanceConfirmNo:
                await ShowRoleMenuAsync(vkUserId, ct);
                break;

            case BotActions.IssuanceCancel:
                await SendCancellationPromptAsync(vkUserId, action.BookingCode, ct);
                break;

            case BotActions.AdminMenu:
                await ShowRoleMenuAsync(vkUserId, ct);
                break;

            case BotActions.AdminEmployees:
                await RequireAdminAsync(vkUserId, ct);
                await messages.SendTextAsync(vkUserId, "Меню сотрудников", BotKeyboards.EmployeesMenu(), ct);
                break;

            case BotActions.AdminEmployeeList:
                await HandleEmployeeListAsync(vkUserId, ct);
                break;

            case BotActions.AdminEmployeeRole:
                await PromptAdminTextAsync(vkUserId, BotActions.AdminEmployeeRole, "Введите VK ID сотрудника для смены роли:", ct);
                break;

            case BotActions.AdminEmployeeRolePick:
                if (action.StaffVkUserId is { } roleStaffVkId && action.RoleId is { } targetRoleId)
                {
                    {
                        var actorId = await GetUserIdAsync(vkUserId, ct);
                        await ExecuteAdminAsync(vkUserId,
                            () => staffAdministration.AssignRoleAsync(actorId, roleStaffVkId, targetRoleId, ct),
                            "Роль сотрудника обновлена.", ct);
                    }
                }

                break;

            case BotActions.AdminEmployeeZone:
                await PromptAdminTextAsync(vkUserId, BotActions.AdminEmployeeZone, "Введите VK ID сотрудника зоны:", ct);
                break;

            case BotActions.AdminEmployeeBlock:
                await PromptAdminTextAsync(vkUserId, BotActions.AdminEmployeeBlock, "Введите VK ID сотрудника для блокировки:", ct);
                break;

            case BotActions.AdminEmployeeUnblock:
                await PromptAdminTextAsync(vkUserId, BotActions.AdminEmployeeUnblock, "Введите VK ID сотрудника для разблокировки:", ct);
                break;

            case BotActions.AdminActivities:
                await RequireAdminAsync(vkUserId, ct);
                await messages.SendTextAsync(vkUserId, "Меню активностей и QR", BotKeyboards.ActivitiesMenu(), ct);
                break;

            case BotActions.AdminActivityPoints:
                await HandleActivityPointsAsync(vkUserId, action, ct);
                break;

            case BotActions.AdminActivityPointsSet:
                if (action.ActivityId is { } actId && action.ProductId is { } points)
                {
                    var actorId2 = await GetUserIdAsync(vkUserId, ct);
                    await ExecuteAdminAsync(vkUserId,
                        () => activityAdministration.SetActivityPointsAsync(actorId2, actId, points, ct),
                        "Баллы активности обновлены.", ct);
                }

                break;

            case BotActions.AdminActivityEnable:
                if (action.ActivityId is { } eaId && action.Enable is { } enable)
                {
                    var actorId3 = await GetUserIdAsync(vkUserId, ct);
                    await ExecuteAdminAsync(vkUserId,
                        () => activityAdministration.SetActivityEnabledAsync(actorId3, eaId, enable, ct),
                        enable ? "Активность включена." : "Активность выключена.", ct);
                }

                break;

            case BotActions.AdminActivityQrCreate:
                await HandleCreateQrAsync(vkUserId, action, ct);
                break;

            case BotActions.AdminActivityQrDisable:
                await BeginActivitySelectionAsync(vkUserId, BotActions.AdminActivityQrDisable, "Введите ID активности, QR которого отключить:", ct);
                break;

            case BotActions.AdminActivityQrReissue:
                await BeginActivitySelectionAsync(vkUserId, BotActions.AdminActivityQrReissue, "Введите ID активности для перевыпуска QR:", ct);
                break;

            case BotActions.AdminStocksToday:
                await HandleStocksTodayAsync(vkUserId, ct);
                break;

            case BotActions.AdminStocksDates:
                await RequireAdminAsync(vkUserId, ct);
                await messages.SendTextAsync(vkUserId, "Введите дату (ГГГГ-ММ-ДД):", null, ct);
                await store.SetStateAsync(vkUserId, BotConversationState.WaitingForStockDate, null, ct);
                break;

            case BotActions.AdminStockSetQuota:
                await HandleStockDateInputAsync(vkUserId, new ContextModel(), ct);
                break;

            case BotActions.AdminStockPickProduct:
                if (action.ProductId is { } productId && DateOnly.TryParse(action.DateValue, out var qDate))
                {
                    await HandleStockDateInputAsync(vkUserId, new ContextModel { Date = qDate, ProductId = productId }, ct);
                }

                break;

            case BotActions.AdminReservations:
                await HandleReservationsAsync(vkUserId, ct);
                break;

            case BotActions.AdminIssuances:
                await HandleIssuancesAsync(vkUserId, ct);
                break;

            case BotActions.AdminIssuanceReverse:
                await RequireAdminAsync(vkUserId, ct);
                await messages.SendTextAsync(vkUserId, "Введите ID выдачи для реверса:", null, ct);
                await store.SetStateAsync(vkUserId, BotConversationState.WaitingForIssuanceReversalId, null, ct);
                break;

            case BotActions.AdminPlayers:
                await RequireAdminAsync(vkUserId, ct);
                await messages.SendTextAsync(vkUserId, "Меню участников", BotKeyboards.PlayersMenu(), ct);
                break;

            case BotActions.AdminPlayerFind:
                await PromptPlayerVkIdAsync(vkUserId, BotActions.AdminPlayerFind, "Введите VK ID игрока:", ct);
                break;

            case BotActions.AdminPlayerAccrualHistory:
                await PromptPlayerVkIdAsync(vkUserId, BotActions.AdminPlayerAccrualHistory, "Введите VK ID игрока:", ct);
                break;

            case BotActions.AdminPlayerReservationHistory:
                await PromptPlayerVkIdAsync(vkUserId, BotActions.AdminPlayerReservationHistory, "Введите VK ID игрока:", ct);
                break;

            case BotActions.AdminPlayerIssuanceHistory:
                await PromptPlayerVkIdAsync(vkUserId, BotActions.AdminPlayerIssuanceHistory, "Введите VK ID игрока:", ct);
                break;

            case BotActions.AdminPlayerBalanceAdjust:
                await PromptPlayerVkIdAsync(vkUserId, BotActions.AdminPlayerBalanceAdjust, "Введите VK ID игрока для корректировки баланса:", ct);
                break;

            case BotActions.AdminReports:
                await RequireAdminAsync(vkUserId, ct);
                await messages.SendTextAsync(vkUserId, "Меню отчётов", BotKeyboards.ReportsMenu(), ct);
                break;

            case BotActions.AdminReportDaily:
                await HandleDailyReportAsync(vkUserId, ct);
                break;

            case BotActions.AdminReportAccrualsCsv:
                await SendCsvAsync(vkUserId, () => reportService.ExportAccrualsCsvAsync(DefaultFrom(), DefaultTo(), ct), "nacisleniya.csv", ct);
                break;

            case BotActions.AdminReportRegistrationsCsv:
                await SendCsvAsync(vkUserId, () => reportService.ExportRegistrationsCsvAsync(DefaultFrom(), DefaultTo(), ct), "registracii.csv", ct);
                break;

            case BotActions.AdminReportReservationsCsv:
                await SendCsvAsync(vkUserId, () => reportService.ExportReservationsCsvAsync(DefaultFrom(), DefaultTo(), ct), "broni.csv", ct);
                break;

            case BotActions.AdminReportIssuancesCsv:
                await SendCsvAsync(vkUserId, () => reportService.ExportIssuancesCsvAsync(DefaultFrom(), DefaultTo(), ct), "vydachi.csv", ct);
                break;

            case BotActions.AdminReportStocksCsv:
                await SendCsvAsync(vkUserId, () => reportService.ExportStocksCsvAsync(DefaultFrom(), DefaultTo(), ct), "ostatki.csv", ct);
                break;

            default:
                await messages.SendTextAsync(vkUserId, "Неизвестное действие.", null, ct);
                break;
        }
    }

    // =====================================================================================
    // /start
    // =====================================================================================

    private async Task RunStartFlowAsync(long vkUserId, CancellationToken ct)
    {
        var user = await db.Users
            .Include(u => u.UsersToRoles)
            .Include(u => u.StaffProfile)
            .FirstOrDefaultAsync(u => u.VkId == vkUserId, ct);

        if (user is null || user.StaffProfile is null)
        {
            await PromptPinAsync(vkUserId, ct);
            return;
        }

        if (user.StaffProfile.Status == StaffStatus.Blocked)
        {
            await messages.SendTextAsync(vkUserId, "Доступ заблокирован. Обратитесь к администратору.", null, ct);
            return;
        }

        var hasStaffRole = user.UsersToRoles.Any(ur => _staffRoleIds.Contains(ur.RoleId));
        if (hasStaffRole)
        {
            // Уже зарегистрирован как сотрудник.
            await store.SetStateAsync(vkUserId, BotConversationState.None, null, ct);
            await ShowRoleMenuAsync(vkUserId, ct, user);
            return;
        }

        await PromptPinAsync(vkUserId, ct);
    }

    private async Task PromptPinAsync(long vkUserId, CancellationToken ct)
    {
        var conv = await store.GetAsync(vkUserId, ct);
        if (conv?.LockedUntil is { } locked && locked > DateTime.UtcNow)
        {
            await messages.SendTextAsync(vkUserId, "Слишком много попыток. Попробуйте позже.", null, ct);
            return;
        }

        await messages.SendTextAsync(vkUserId, "Введите PIN-код", null, ct);
        await store.SetStateAsync(vkUserId, BotConversationState.WaitingForPin, null, ct);
    }

    // =====================================================================================
    // PIN
    // =====================================================================================

    private async Task HandlePinAsync(long vkUserId, string pin, CancellationToken ct)
    {
        var conv = await store.GetAsync(vkUserId, ct);
        var now = DateTime.UtcNow;

        if (conv?.LockedUntil is { } lockedUntil && lockedUntil > now)
        {
            await messages.SendTextAsync(vkUserId, "Слишком много попыток. Попробуйте позже.", null, ct);
            return;
        }

        var pinHash = options.Value.PinHash;
        if (string.IsNullOrEmpty(pinHash) || !pinVerifier.Verify(pin, pinHash))
        {
            var attempts = (conv?.FailedPinAttempts ?? 0) + 1;
            var entity = conv ?? new BotConversation { VkUserId = vkUserId };

            if (attempts >= MaxPinAttempts)
            {
                entity.FailedPinAttempts = 0;
                entity.LockedUntil = now.Add(LockoutDuration);
                await store.SetAsync(entity, ct);
                await messages.SendTextAsync(vkUserId, $"{PinIncorrect}\n{LockoutMessage}", null, ct);
            }
            else
            {
                entity.FailedPinAttempts = attempts;
                await store.SetAsync(entity, ct);
                await messages.SendTextAsync(vkUserId, PinIncorrect, null, ct);
            }

            return;
        }

        // Правильный PIN.
        if (conv is null)
        {
            conv = new BotConversation { VkUserId = vkUserId };
        }

        conv.FailedPinAttempts = 0;
        conv.LockedUntil = null;
        await store.SetAsync(conv, ct);

        await messages.SendTextAsync(vkUserId, "Моя роль в проекте", BotKeyboards.RoleSelection(), ct);
        await store.SetStateAsync(vkUserId, BotConversationState.WaitingForRole, null, ct);
    }

    // =====================================================================================
    // Роль
    // =====================================================================================

    private async Task HandleSelectRoleAsync(long vkUserId, int roleId, CancellationToken ct)
    {
        if (roleId is not RoleIds.ZoneStaff and not RoleIds.IssuanceStaff and not RoleIds.Administrator)
        {
            await messages.SendTextAsync(vkUserId, "Недопустимая роль.", null, ct);
            return;
        }

        await staffRegistration.RegisterAsync(vkUserId, roleId, ct);
        await store.SetStateAsync(vkUserId, BotConversationState.None, null, ct);
        await ShowRoleMenuAsync(vkUserId, ct);
    }

    private async Task ShowRoleMenuAsync(long vkUserId, CancellationToken ct, User? loaded = null)
    {
        User user = loaded ?? await staffAccess.RequireActiveStaffAsync(vkUserId, ct);

        if (user.UsersToRoles.Any(ur => ur.RoleId == RoleIds.Administrator))
        {
            await messages.SendTextAsync(vkUserId, "Меню администратора", BotKeyboards.AdminMenu(), ct);
        }
        else if (user.UsersToRoles.Any(ur => ur.RoleId == RoleIds.ZoneStaff))
        {
            await messages.SendTextAsync(vkUserId, "Меню сотрудника зоны", BotKeyboards.ZoneStaffMenu(), ct);
        }
        else if (user.UsersToRoles.Any(ur => ur.RoleId == RoleIds.IssuanceStaff))
        {
            await messages.SendTextAsync(vkUserId, "Меню сотрудника выдачи", BotKeyboards.IssuanceStaffMenu(), ct);
        }
        else
        {
            await messages.SendTextAsync(vkUserId, "Не определена роль сотрудника.", null, ct);
        }
    }

    // =====================================================================================
    // Моя роль
    // =====================================================================================

    private async Task SendMyRoleAsync(long vkUserId, CancellationToken ct)
    {
        var user = await staffAccess.RequireActiveStaffAsync(vkUserId, ct);
        var roleNames = user.UsersToRoles
            .Where(ur => _staffRoleIds.Contains(ur.RoleId))
            .Select(ur => RoleName(ur.RoleId))
            .ToList();
        if (roleNames.Count == 0)
        {
            await messages.SendTextAsync(vkUserId, "Штатная роль не назначена.", null, ct);
            return;
        }

        var zoneName = "не назначена";
        if (user.StaffProfile?.ZoneId is { } zoneId)
        {
            zoneName = (await db.Zones.FindAsync(new object[] { zoneId }, ct))?.Name ?? zoneId.ToString();
        }

        var status = user.StaffProfile?.Status == StaffStatus.Blocked ? "заблокирован" : "активен";
        await messages.SendTextAsync(vkUserId, $"Роль: {string.Join(", ", roleNames)}\nЗона: {zoneName}\nСтатус: {status}", null, ct);
    }

    // =====================================================================================
    // Зона: QR-коды
    // =====================================================================================

    private async Task HandleZoneQrCodesAsync(long vkUserId, CancellationToken ct)
    {
        var user = await staffAccess.RequireActiveStaffAsync(vkUserId, ct);
        var zoneId = user.StaffProfile?.ZoneId;
        if (zoneId is null)
        {
            await messages.SendTextAsync(vkUserId, "Вам ещё не назначена зона. Обратитесь к администратору.", null, ct);
            return;
        }

        var activities = await db.Activities
            .AsNoTracking()
            .Include(a => a.QrCodes)
            .Where(a => a.ZoneId == zoneId.Value && a.Enabled)
            .ToListAsync(ct);

        var sent = 0;
        foreach (var activity in activities)
        {
            var qr = activity.QrCodes.FirstOrDefault(q => q.Enabled && (q.ExpiresAt is null || q.ExpiresAt > DateTime.UtcNow));
            if (qr is null)
            {
                continue;
            }

            var link = QrImageService.BuildMiniAppQrLink(options.Value.AppId, qr.Token);
            var qrBytes = QrImageService.GeneratePng(link);
            var caption = $"{activity.Name}\nБаллы: {activity.Points}";
            await messages.SendPhotoAsync(vkUserId, caption, qrBytes, $"qr_{activity.Id}.png", BotKeyboards.ZoneStaffMenu(), ct);
            sent++;
        }

        if (sent == 0)
        {
            await messages.SendTextAsync(vkUserId, "В вашей зоне сейчас нет активных QR-кодов.", BotKeyboards.ZoneStaffMenu(), ct);
        }
    }

    // =====================================================================================
    // Выдача
    // =====================================================================================

    private async Task SendIssueConfirmAsync(long vkUserId, string? bookingCode, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(bookingCode))
        {
            await messages.SendTextAsync(vkUserId, "Код брони отсутствует.", null, ct);
            return;
        }

        await messages.SendTextAsync(vkUserId, "Подарок физически передан участнику?", BotKeyboards.IssueConfirm(bookingCode), ct);
    }

    private async Task HandleIssueConfirmYesAsync(long vkUserId, string? bookingCode, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(bookingCode))
        {
            await messages.SendTextAsync(vkUserId, "Код брони отсутствует.", null, ct);
            return;
        }

        await staffAccess.RequireRoleAsync(vkUserId, new[] { RoleIds.IssuanceStaff, RoleIds.Administrator }, ct);
        var outcome = await issuanceService.ConfirmAsync(await GetUserIdAsync(vkUserId, ct), bookingCode, ct);
        await messages.SendTextAsync(vkUserId, outcome.Success ? "Выдача подтверждена." : outcome.Message, null, ct);
    }

    private async Task SendCancellationPromptAsync(long vkUserId, string? bookingCode, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(bookingCode))
        {
            await messages.SendTextAsync(vkUserId, "Код брони отсутствует.", null, ct);
            return;
        }

        var context = new ContextModel { BookingCode = bookingCode };
        await messages.SendTextAsync(vkUserId, "Укажите причину отмены", null, ct);
        await store.SetStateAsync(vkUserId, BotConversationState.WaitingForCancellationReason, ConversationContext.Serialize(context), ct);
    }

    // =====================================================================================
    // Admin helpers
    // =====================================================================================

    private async Task RequireAdminAsync(long vkUserId, CancellationToken ct) =>
        await staffAccess.RequireRoleAsync(vkUserId, new[] { RoleIds.Administrator }, ct);

    private async Task<int> GetUserIdAsync(long vkUserId, CancellationToken ct) =>
        await db.Users.Where(u => u.VkId == vkUserId).Select(u => u.Id).FirstOrDefaultAsync(ct);

    private async Task ExecuteAdminAsync(long vkUserId, Func<Task> op, string successMessage, CancellationToken ct)
    {
        await op();
        await messages.SendTextAsync(vkUserId, successMessage, BotKeyboards.AdminMenu(), ct);
    }

    /// <summary>Временный механизм: ввод текста для админ-действий (смена роли, блокировка, зона, id активности).</summary>
    private Task PromptAdminTextAsync(long vkUserId, string action, string prompt, CancellationToken ct)
    {
        return PromptWithPendingAsync(vkUserId, action, prompt, BotConversationState.WaitingForAdminText, ct);
    }

    private Task PromptPlayerVkIdAsync(long vkUserId, string action, string prompt, CancellationToken ct)
    {
        return PromptWithPendingAsync(vkUserId, action, prompt, BotConversationState.WaitingForPlayerVkId, ct);
    }

    private async Task PromptWithPendingAsync(long vkUserId, string action, string prompt, BotConversationState pendingId, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);
        var ctx = new ContextModel { PendingRoleAction = action };
        await messages.SendTextAsync(vkUserId, prompt, null, ct);
        await store.SetStateAsync(vkUserId, pendingId, ConversationContext.Serialize(ctx), ct);
    }

    private async Task HandleEmployeeListAsync(long vkUserId, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);
        var list = await staffAdministration.GetStaffListAsync(ct);
        if (list.Count == 0)
        {
            await messages.SendTextAsync(vkUserId, "Сотрудников пока нет.", BotKeyboards.EmployeesMenu(), ct);
            return;
        }

        var sb = new StringBuilder();
        foreach (var m in list)
        {
            sb.AppendLine($"• VK {m.VkUserId} (id {m.UserId}): {string.Join(", ", m.RoleNames)} | {m.Status} | зона {m.ZoneId?.ToString() ?? "—"}");
        }

        await messages.SendTextAsync(vkUserId, sb.ToString().TrimEnd(), BotKeyboards.EmployeesMenu(), ct);
    }

    private async Task HandleActivityPointsAsync(long vkUserId, BotAction action, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);
        if (action.ActivityId is { } actId)
        {
            await messages.SendTextAsync(vkUserId, "Введите новые баллы:", null, ct);
            await store.SetStateAsync(vkUserId, BotConversationState.WaitingForActivityPoints, ConversationContext.Serialize(new ContextModel { PendingRoleAction = BotActions.AdminActivityPoints, ActivityIdText = actId.ToString() }), ct);
            return;
        }

        // Нет id активности — запрашиваем.
        await BeginActivitySelectionAsync(vkUserId, BotActions.AdminActivityPoints, "Введите ID активности для изменения баллов:", ct);
    }

    private async Task BeginActivitySelectionAsync(long vkUserId, string action, string prompt, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);
        var ctx = new ContextModel { PendingRoleAction = action };
        await messages.SendTextAsync(vkUserId, prompt, null, ct);
        await store.SetStateAsync(vkUserId, BotConversationState.WaitingForActivityId, ConversationContext.Serialize(ctx), ct);
    }

    private async Task HandleCreateQrAsync(long vkUserId, BotAction action, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);
        if (action.ActivityId is { } actId)
        {
            var actorId = await GetUserIdAsync(vkUserId, ct);
            await ExecuteQrAsync(vkUserId, () => activityAdministration.CreateQrAsync(actorId, actId, ct), ct);
            return;
        }

        await BeginActivitySelectionAsync(vkUserId, BotActions.AdminActivityQrCreate, "Введите ID активности для создания QR:", ct);
    }

    private async Task HandleStocksTodayAsync(long vkUserId, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);
        var stocks = await stockAdministration.GetStocksAsync(clock.MoscowToday, ct);
        await SendStocksAsync(vkUserId, stocks, ct);
    }

    private async Task SendStocksAsync(long vkUserId, IReadOnlyList<DailyStockViewDto> stocks, CancellationToken ct)
    {
        if (stocks.Count == 0)
        {
            await messages.SendTextAsync(vkUserId, "Остатков на дату нет.", BotKeyboards.StocksMenu(), ct);
            return;
        }

        var sb = new StringBuilder();
        foreach (var s in stocks)
        {
            sb.AppendLine($"• {s.ProductId}: {s.ProductName} — квота {s.Quota}, забр {s.Reserved}, выдано {s.Issued}, доступно {s.Available}");
        }

        await messages.SendTextAsync(vkUserId, sb.ToString().TrimEnd(), BotKeyboards.StocksMenu(), ct);
    }

    /// <summary>Первый шаг потока квоты: ждём дату (или используем сегодня), затем выбор товара.</summary>
    private async Task HandleStockDateInputAsync(long vkUserId, ContextModel ctx, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);
        var date = ctx.Date ?? clock.MoscowToday;
        await messages.SendTextAsync(vkUserId, "Введите дату квоты (ГГГГ-ММ-ДД, Enter = сегодня):", null, ct);
        await store.SetStateAsync(vkUserId, BotConversationState.WaitingForStockDate, ConversationContext.Serialize(new ContextModel { Date = date }), ct);
    }

    private async Task HandleReservationsAsync(long vkUserId, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);
        var reservations = await issuanceAdministration.GetActiveReservationsAsync(ct);
        if (reservations.Count == 0)
        {
            await messages.SendTextAsync(vkUserId, "Активных броней нет.", BotKeyboards.ReservationsMenu(), ct);
            return;
        }

        var sb = new StringBuilder();
        foreach (var r in reservations.Take(30))
        {
            sb.AppendLine($"• {r.BookingCode} | {r.ProductName} | VK {r.VkUserId} | до {ToMoscowTime(r.ExpiresAt):HH:mm}");
        }

        await messages.SendTextAsync(vkUserId, sb.ToString().TrimEnd(), BotKeyboards.ReservationsMenu(), ct);
    }

    private async Task HandleIssuancesAsync(long vkUserId, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);
        var issuances = await issuanceAdministration.GetRecentIssuancesAsync(30, ct);
        if (issuances.Count == 0)
        {
            await messages.SendTextAsync(vkUserId, "Выдач пока нет.", BotKeyboards.ReservationsMenu(), ct);
            return;
        }

        var sb = new StringBuilder();
        foreach (var i in issuances)
        {
            sb.AppendLine($"• id {i.IssuanceId} | {i.ProductName} | VK {i.VkUserId} | {ToMoscowTime(i.IssuedAt):HH:mm} | {i.Status}");
        }

        await messages.SendTextAsync(vkUserId, sb.ToString().TrimEnd(), BotKeyboards.ReservationsMenu(), ct);
    }

    private async Task HandleDailyReportAsync(long vkUserId, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);
        var rows = await reportService.GetDailySummaryAsync(clock.MoscowToday, ct);
        var sb = new StringBuilder("Ежедневная сводка:");
        foreach (var r in rows)
        {
            sb.AppendLine($"\n{r.Date}: рег. {r.Registrations}, начисл. {r.Accruals}, выдач {r.Issuances}, броней {r.Reservations}");
        }

        await messages.SendTextAsync(vkUserId, sb.ToString(), BotKeyboards.ReportsMenu(), ct);
    }

    private async Task SendCsvAsync(long vkUserId, Func<Task<string>> export, string fileName, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);
        var csv = await export();
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();
        await messages.SendDocumentAsync(vkUserId, "CSV-отчёт", bytes, fileName, ct);
    }

    private async Task ExecuteQrAsync(long vkUserId, Func<Task<QrCodeViewDto>> create, CancellationToken ct)
    {
        var qr = await create();
        var link = QrImageService.BuildMiniAppQrLink(options.Value.AppId, qr.Token);
        var bytes = QrImageService.GeneratePng(link);
        await messages.SendPhotoAsync(vkUserId, $"{qr.ActivityName}: QR-код", bytes, $"qr_{qr.QrCodeId}.png", BotKeyboards.ActivitiesMenu(), ct);
    }

    private DateOnly DefaultFrom() => clock.MoscowToday.AddDays(-7);
    private DateOnly DefaultTo() => clock.MoscowToday;

    private static DateTime ToMoscowTime(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), MoscowTz());

    private static TimeZoneInfo MoscowTz() => TimeZoneInfo.FindSystemTimeZoneById(
        OperatingSystem.IsWindows() ? "Russian Standard Time" : "Europe/Moscow");

    private static string RoleName(int roleId) => roleId switch
    {
        RoleIds.ZoneStaff => RoleNames.ZoneStaff,
        RoleIds.IssuanceStaff => RoleNames.IssuanceStaff,
        RoleIds.Administrator => RoleNames.Administrator,
        _ => $"Role {roleId}"
    };

    // =====================================================================================
    // Plain text routing
    // =====================================================================================

    private async Task HandlePlainTextAsync(long vkUserId, BotConversationState state, ContextModel ctx, string text, CancellationToken ct)
    {
        switch (state)
        {
            case BotConversationState.WaitingForPin:
                await HandlePinAsync(vkUserId, text, ct);
                break;

            case BotConversationState.WaitingForRole:
                await messages.SendTextAsync(vkUserId, "Пожалуйста, выберите роль на клавиатуре.", BotKeyboards.RoleSelection(), ct);
                break;

            case BotConversationState.WaitingForBookingCode:
                await HandleBookingCodeAsync(vkUserId, text, ct);
                break;

            case BotConversationState.WaitingForCancellationReason:
                await HandleCancellationReasonAsync(vkUserId, ctx, text, ct);
                break;

            case BotConversationState.WaitingForAdminText:
                await HandleAdminTextAsync(vkUserId, ctx, text, ct);
                break;

            case BotConversationState.WaitingForActivityId:
                await HandleActivityIdAsync(vkUserId, ctx, text, ct);
                break;

            case BotConversationState.WaitingForActivityPoints:
                await HandleActivityPointsTextAsync(vkUserId, ctx, text, ct);
                break;

            case BotConversationState.WaitingForStockDate:
                await HandleStockDateTextAsync(vkUserId, ctx, text, ct);
                break;

            case BotConversationState.WaitingForStockQuota:
                await HandleStockQuotaTextAsync(vkUserId, ctx, text, ct);
                break;

            case BotConversationState.WaitingForStockReason:
                await HandleStockQuotaReasonAsync(vkUserId, ctx, text, ct);
                break;

            case BotConversationState.WaitingForIssuanceReversalId:
                await HandleIssuanceReversalIdAsync(vkUserId, ctx, text, ct);
                break;

            case BotConversationState.WaitingForIssuanceReversalReason:
                await HandleIssuanceReversalReasonAsync(vkUserId, ctx, text, ct);
                break;

            case BotConversationState.WaitingForPlayerVkId:
                await HandlePlayerVkIdAsync(vkUserId, ctx, text, ct);
                break;

            case BotConversationState.WaitingForBalanceCorrection:
                await HandleBalanceCorrectionAsync(vkUserId, ctx, text, ct);
                break;

            case BotConversationState.WaitingForCorrectionReason:
                await HandleCorrectionReasonAsync(vkUserId, ctx, text, ct);
                break;

            default:
                await RunStartFlowAsync(vkUserId, ct);
                break;
        }
    }

    // --- Booking code (issuance check) ---
    private async Task HandleBookingCodeAsync(long vkUserId, string code, CancellationToken ct)
    {
        var outcome = await issuanceService.ScanAsync(await GetUserIdAsync(vkUserId, ct), code, ct);
        if (outcome.Valid)
        {
            var expiresText = outcome.ExpiresAt is { } at ? ToMoscowTime(at).ToString("HH:mm") : "—";
            var message = $"{outcome.ProductName}\nБронь действует до: {expiresText}";
            // В кнопки передаём настоящий код брони (а не ProductId), иначе подтверждение выдачи
            // не найдёт резервацию по BookingCode.
            await messages.SendTextAsync(vkUserId, message, BotKeyboards.IssueActions(outcome.BookingCode ?? code), ct);
        }
        else
        {
            await messages.SendTextAsync(vkUserId, outcome.Message, null, ct);
        }

        await store.SetStateAsync(vkUserId, BotConversationState.None, null, ct);
    }

    // --- Cancellation reason ---
    private async Task HandleCancellationReasonAsync(long vkUserId, ContextModel ctx, string reason, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            await messages.SendTextAsync(vkUserId, "Укажите непустую причину", null, ct);
            return;
        }

        if (string.IsNullOrWhiteSpace(ctx.BookingCode))
        {
            await messages.SendTextAsync(vkUserId, "Код брони отсутствует. Вернитесь к проверке брони.", null, ct);
            await store.SetStateAsync(vkUserId, BotConversationState.None, null, ct);
            return;
        }

        try
        {
            await issuanceService.CancelActiveReservationAsync(await GetUserIdAsync(vkUserId, ct), ctx.BookingCode, reason, ct);
            await messages.SendTextAsync(vkUserId, "Бронь отменена. Товар возвращён в остаток.", null, ct);
        }
        catch (DomainException ex)
        {
            await messages.SendTextAsync(vkUserId, ex.Message, null, ct);
        }

        await store.SetStateAsync(vkUserId, BotConversationState.None, null, ct);
    }

    // --- Admin text (role change, block/unblock, zone) ---
    private async Task HandleAdminTextAsync(long vkUserId, ContextModel ctx, string text, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);

        // Шаг 2 «назначить зону»: ожидаем id зоны.
        if (ctx.PendingRoleAction == BotActions.AdminEmployeeZone.ToString() + ":zone")
        {
            if (ctx.StaffVkUserId is not { } staffId || !int.TryParse(text.Trim(), out var zoneId))
            {
                await messages.SendTextAsync(vkUserId, "Введите корректный ID зоны.", null, ct);
                return;
            }

            await staffAdministration.AssignZoneAsync(await GetUserIdAsync(vkUserId, ct), staffId, zoneId, ct);
            await messages.SendTextAsync(vkUserId, "Зона назначена.", BotKeyboards.EmployeesMenu(), ct);
            await store.SetStateAsync(vkUserId, BotConversationState.None, null, ct);
            return;
        }

        if (!long.TryParse(text.Trim(), out var staffVkId))
        {
            await messages.SendTextAsync(vkUserId, "Введите корректный VK ID (число).", null, ct);
            return;
        }

        var actorId = await GetUserIdAsync(vkUserId, ct);
        switch (ctx.PendingRoleAction)
        {
            case BotActions.AdminEmployeeRole:
                await messages.SendTextAsync(vkUserId, "Выберите новую роль:", BotKeyboards.RolePick(staffVkId), ct);
                await store.SetStateAsync(vkUserId, BotConversationState.None, ConversationContext.Serialize(new ContextModel { PendingRoleAction = BotActions.AdminEmployeeRole, StaffVkUserId = staffVkId }), ct);
                break;

            case BotActions.AdminEmployeeZone:
                await messages.SendTextAsync(vkUserId, "Введите ID зоны:", null, ct);
                await store.SetStateAsync(vkUserId, BotConversationState.WaitingForAdminText, ConversationContext.Serialize(new ContextModel { PendingRoleAction = BotActions.AdminEmployeeZone.ToString() + ":zone", StaffVkUserId = staffVkId }), ct);
                break;

            case BotActions.AdminEmployeeBlock:
                await staffAdministration.BlockStaffAsync(actorId, staffVkId, ct);
                await messages.SendTextAsync(vkUserId, "Сотрудник заблокирован.", BotKeyboards.EmployeesMenu(), ct);
                await store.SetStateAsync(vkUserId, BotConversationState.None, null, ct);
                break;

            case BotActions.AdminEmployeeUnblock:
                await staffAdministration.UnblockStaffAsync(actorId, staffVkId, ct);
                await messages.SendTextAsync(vkUserId, "Сотрудник разблокирован.", BotKeyboards.EmployeesMenu(), ct);
                await store.SetStateAsync(vkUserId, BotConversationState.None, null, ct);
                break;

            default:
                await messages.SendTextAsync(vkUserId, "Неизвестное действие.", null, ct);
                break;
        }
    }

    // --- Activity id selection (points, qr create, qr disable, qr reissue) ---
    private async Task HandleActivityIdAsync(long vkUserId, ContextModel ctx, string text, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);
        if (!int.TryParse(text.Trim(), out var activityId))
        {
            await messages.SendTextAsync(vkUserId, "Введите корректный ID активности (число).", null, ct);
            return;
        }

        var actorId = await GetUserIdAsync(vkUserId, ct);
        switch (ctx.PendingRoleAction)
        {
            case BotActions.AdminActivityPoints:
                await messages.SendTextAsync(vkUserId, "Введите новые баллы:", null, ct);
                await store.SetStateAsync(vkUserId, BotConversationState.WaitingForActivityPoints, ConversationContext.Serialize(new ContextModel { PendingRoleAction = BotActions.AdminActivityPoints, ActivityIdText = activityId.ToString() }), ct);
                break;

            case BotActions.AdminActivityQrCreate:
                await ExecuteQrAsync(vkUserId, () => activityAdministration.CreateQrAsync(actorId, activityId, ct), ct);
                break;

            case BotActions.AdminActivityQrDisable:
                await HandleQrDisableAsync(vkUserId, activityId, actorId, ct);
                break;

            case BotActions.AdminActivityQrReissue:
                await ExecuteQrAsync(vkUserId, () => activityAdministration.ReissueQrAsync(actorId, activityId, ct), ct);
                break;

            default:
                await messages.SendTextAsync(vkUserId, "Неизвестное действие.", null, ct);
                break;
        }
    }

    private async Task HandleQrDisableAsync(long vkUserId, int activityId, int actorId, CancellationToken ct)
    {
        // Отключаем «активный» QR выбранной активности — запрашиваем id QR-кода.
        await messages.SendTextAsync(vkUserId, "Введите ID QR-кода для отключения:", null, ct);
        await store.SetStateAsync(vkUserId, BotConversationState.WaitingForAdminText,
            ConversationContext.Serialize(new ContextModel { PendingRoleAction = BotActions.AdminActivityQrDisable, ActivityIdText = activityId.ToString() }), ct);
    }

    // --- Activity points text ---
    private async Task HandleActivityPointsTextAsync(long vkUserId, ContextModel ctx, string text, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);
        if (ctx.ActivityIdText is not { } actIdText || !int.TryParse(actIdText, out var activityId))
        {
            await messages.SendTextAsync(vkUserId, "Активность не выбрана.", null, ct);
            return;
        }

        if (!int.TryParse(text.Trim(), out var points) || points < 0)
        {
            await messages.SendTextAsync(vkUserId, "Введите корректное неотрицательное число баллов.", null, ct);
            return;
        }

        await activityAdministration.SetActivityPointsAsync(await GetUserIdAsync(vkUserId, ct), activityId, points, ct);
        await messages.SendTextAsync(vkUserId, "Баллы активности обновлены.", BotKeyboards.ActivitiesMenu(), ct);
        await store.SetStateAsync(vkUserId, BotConversationState.None, null, ct);
    }

    // --- Stock date ---
    private async Task HandleStockDateTextAsync(long vkUserId, ContextModel ctx, string text, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);
        var date = DateOnly.TryParse(text.Trim(), out var parsedDate) ? parsedDate : ctx.Date ?? clock.MoscowToday;
        var stocks = await stockAdministration.GetStocksAsync(date, ct);
        if (stocks.Count == 0)
        {
            await messages.SendTextAsync(vkUserId, "На эту дату остатков нет.", BotKeyboards.StocksMenu(), ct);
            await store.SetStateAsync(vkUserId, BotConversationState.None, null, ct);
            return;
        }

        var sb = new StringBuilder("Выберите товар (введите ID продукта):\n");
        foreach (var s in stocks)
        {
            sb.AppendLine($"• {s.ProductId}: {s.ProductName} — доступно {s.Available}");
        }

        await messages.SendTextAsync(vkUserId, sb.ToString().TrimEnd(), null, ct);
        await store.SetStateAsync(vkUserId, BotConversationState.WaitingForStockQuota,
            ConversationContext.Serialize(new ContextModel { Date = date }), ct);
    }

    // --- Stock quota ---
    private async Task HandleStockQuotaTextAsync(long vkUserId, ContextModel ctx, string text, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);
        if (ctx.ProductId is null)
        {
            if (!int.TryParse(text.Trim(), out var productId))
            {
                await messages.SendTextAsync(vkUserId, "Введите корректный ID продукта (число).", null, ct);
                return;
            }

            ctx.ProductId = productId;
            await messages.SendTextAsync(vkUserId, "Введите новую квоту (целое число):", null, ct);
            await store.SetStateAsync(vkUserId, BotConversationState.WaitingForStockQuota, ConversationContext.Serialize(ctx), ct);
            return;
        }

        if (!int.TryParse(text.Trim(), out var quota) || quota < 0)
        {
            await messages.SendTextAsync(vkUserId, "Введите корректное неотрицательное число квоты.", null, ct);
            return;
        }

        ctx.NewQuota = quota;
        await messages.SendTextAsync(vkUserId, "Укажите причину изменения квоты:", null, ct);
        await store.SetStateAsync(vkUserId, BotConversationState.WaitingForStockReason, ConversationContext.Serialize(ctx), ct);
    }

    // --- Stock quota reason ---
    private async Task HandleStockQuotaReasonAsync(long vkUserId, ContextModel ctx, string reason, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);
        if (string.IsNullOrWhiteSpace(reason))
        {
            await messages.SendTextAsync(vkUserId, "Укажите непустую причину", null, ct);
            return;
        }

        if (ctx.ProductId is not { } productId || ctx.Date is not { } date || ctx.NewQuota is not { } quota)
        {
            await messages.SendTextAsync(vkUserId, "Недостаточно данных для установки квоты.", null, ct);
            await store.SetStateAsync(vkUserId, BotConversationState.None, null, ct);
            return;
        }

        await stockAdministration.SetQuotaAsync(await GetUserIdAsync(vkUserId, ct), productId, date, quota, reason, ct);
        await messages.SendTextAsync(vkUserId, "Квота установлена.", BotKeyboards.StocksMenu(), ct);
        await store.SetStateAsync(vkUserId, BotConversationState.None, null, ct);
    }

    // --- Issuance reversal ---
    private async Task HandleIssuanceReversalIdAsync(long vkUserId, ContextModel ctx, string text, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);
        if (!int.TryParse(text.Trim(), out var issuanceId))
        {
            await messages.SendTextAsync(vkUserId, "Введите корректный ID выдачи.", null, ct);
            return;
        }

        await messages.SendTextAsync(vkUserId, "Укажите причину реверса:", null, ct);
        await store.SetStateAsync(vkUserId, BotConversationState.WaitingForIssuanceReversalReason,
            ConversationContext.Serialize(new ContextModel { IssuanceId = issuanceId }), ct);
    }

    private async Task HandleIssuanceReversalReasonAsync(long vkUserId, ContextModel ctx, string reason, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);
        if (string.IsNullOrWhiteSpace(reason))
        {
            await messages.SendTextAsync(vkUserId, "Укажите непустую причину", null, ct);
            return;
        }

        if (ctx.IssuanceId is not { } issuanceId)
        {
            await messages.SendTextAsync(vkUserId, "ID выдачи не выбран.", null, ct);
            await store.SetStateAsync(vkUserId, BotConversationState.None, null, ct);
            return;
        }

        await issuanceService.ReverseIssuanceAsync(await GetUserIdAsync(vkUserId, ct), issuanceId, reason, ct);
        await messages.SendTextAsync(vkUserId, "Реверс выдачи выполнен.", BotKeyboards.ReservationsMenu(), ct);
        await store.SetStateAsync(vkUserId, BotConversationState.None, null, ct);
    }

    // --- Player vk id (find/histories/balance) ---
    private async Task HandlePlayerVkIdAsync(long vkUserId, ContextModel ctx, string text, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);
        if (!long.TryParse(text.Trim(), out var playerVkId))
        {
            await messages.SendTextAsync(vkUserId, "Введите корректный VK ID (число).", null, ct);
            return;
        }

        switch (ctx.PendingRoleAction)
        {
            case BotActions.AdminPlayerFind:
                var player = await playerAdministration.FindByVkIdAsync(playerVkId, ct);
                var playerText = player is null
                    ? "Игрок не найден."
                    : $"Игрок VK {player.VkUserId} (id {player.UserId})\nБаланс: {player.Balance}\nПриз выдан: {player.PrizeIssued}\nРоли: {string.Join(", ", player.RoleNames)}";
                await messages.SendTextAsync(vkUserId, playerText, BotKeyboards.PlayersMenu(), ct);
                break;

            case BotActions.AdminPlayerAccrualHistory:
                var accruals = await playerAdministration.GetAccrualHistoryAsync(playerVkId, ct);
                if (accruals.Count == 0)
                {
                    await messages.SendTextAsync(vkUserId, "Начислений нет.", BotKeyboards.PlayersMenu(), ct);
                }
                else
                {
                    var sb = new StringBuilder();
                    foreach (var a in accruals.Take(30))
                    {
                        sb.AppendLine($"• {a.ActivityName}: +{a.Points} ({ToMoscowTime(a.CreatedAt):dd.MM HH:mm})");
                    }

                    await messages.SendTextAsync(vkUserId, sb.ToString().TrimEnd(), BotKeyboards.PlayersMenu(), ct);
                }

                break;

            case BotActions.AdminPlayerReservationHistory:
                var res = await playerAdministration.GetReservationHistoryAsync(playerVkId, ct);
                if (res.Count == 0)
                {
                    await messages.SendTextAsync(vkUserId, "Бронирований нет.", BotKeyboards.PlayersMenu(), ct);
                }
                else
                {
                    var sb = new StringBuilder();
                    foreach (var r in res.Take(30))
                    {
                        sb.AppendLine($"• {r.BookingCode} | {r.ProductName} | {r.ReservationStatus}");
                    }

                    await messages.SendTextAsync(vkUserId, sb.ToString().TrimEnd(), BotKeyboards.PlayersMenu(), ct);
                }

                break;

            case BotActions.AdminPlayerIssuanceHistory:
                var iss = await playerAdministration.GetIssuanceHistoryAsync(playerVkId, ct);
                if (iss.Count == 0)
                {
                    await messages.SendTextAsync(vkUserId, "Выдач нет.", BotKeyboards.PlayersMenu(), ct);
                }
                else
                {
                    var sb = new StringBuilder();
                    foreach (var i in iss.Take(30))
                    {
                        sb.AppendLine($"• {i.ProductName} | {ToMoscowTime(i.IssuedAt):dd.MM HH:mm} | {i.Status}");
                    }

                    await messages.SendTextAsync(vkUserId, sb.ToString().TrimEnd(), BotKeyboards.PlayersMenu(), ct);
                }

                break;

            case BotActions.AdminPlayerBalanceAdjust:
                await messages.SendTextAsync(vkUserId, "Введите сумму корректировки (целое, может быть отрицательным):", null, ct);
                await store.SetStateAsync(vkUserId, BotConversationState.WaitingForBalanceCorrection,
                    ConversationContext.Serialize(new ContextModel { PlayerVkUserId = playerVkId }), ct);
                break;

            default:
                await messages.SendTextAsync(vkUserId, "Неизвестное действие.", null, ct);
                break;
        }

        if (ctx.PendingRoleAction != BotActions.AdminPlayerBalanceAdjust)
        {
            await store.SetStateAsync(vkUserId, BotConversationState.None, null, ct);
        }
    }

    // --- Balance correction ---
    private async Task HandleBalanceCorrectionAsync(long vkUserId, ContextModel ctx, string text, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);
        if (!int.TryParse(text.Trim(), out var delta))
        {
            await messages.SendTextAsync(vkUserId, "Введите корректное целое число.", null, ct);
            return;
        }

        await messages.SendTextAsync(vkUserId, "Укажите причину корректировки:", null, ct);
        await store.SetStateAsync(vkUserId, BotConversationState.WaitingForCorrectionReason,
            ConversationContext.Serialize(new ContextModel { PlayerVkUserId = ctx.PlayerVkUserId, BalanceDelta = delta }), ct);
    }

    private async Task HandleCorrectionReasonAsync(long vkUserId, ContextModel ctx, string reason, CancellationToken ct)
    {
        await RequireAdminAsync(vkUserId, ct);
        if (string.IsNullOrWhiteSpace(reason))
        {
            await messages.SendTextAsync(vkUserId, "Укажите непустую причину", null, ct);
            return;
        }

        if (ctx.PlayerVkUserId is not { } playerVkId || ctx.BalanceDelta is not { } delta)
        {
            await messages.SendTextAsync(vkUserId, "Недостаточно данных для корректировки.", null, ct);
            await store.SetStateAsync(vkUserId, BotConversationState.None, null, ct);
            return;
        }

        var adj = await playerAdministration.AdjustBalanceAsync(await GetUserIdAsync(vkUserId, ct), playerVkId, delta, reason, ct);
        await messages.SendTextAsync(vkUserId, $"Баланс скорректирован: {adj.BalanceBefore} → {adj.BalanceAfter}.", BotKeyboards.PlayersMenu(), ct);
        await store.SetStateAsync(vkUserId, BotConversationState.None, null, ct);
    }

    // =====================================================================================
    // Error handling
    // =====================================================================================

    private async Task SafeAsync(long vkUserId, Func<Task> op, CancellationToken ct)
    {
        try
        {
            await op();
        }
        catch (DomainException ex)
        {
            await messages.SendTextAsync(vkUserId, ex.Message, null, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "VK bot handling failed for {VkUserId}.", vkUserId);
            await messages.SendTextAsync(vkUserId, "Произошла ошибка. Попробуйте ещё раз.", null, ct);
        }
    }

    private const string PinIncorrect = "Код некорректен";
    private const string LockoutMessage = "Слишком много попыток. Попробуйте позже.";
}