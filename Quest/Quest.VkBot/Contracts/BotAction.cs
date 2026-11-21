using System.Text.Json;

namespace Quest.VkBot.Contracts;

/// <summary>Константы действий кнопок (payload.action). Навигация ведётся строго по этим ключам.</summary>
public static class BotActions
{
    // Выбор роли / старт
    public const string StaffStart = "staff.start";
    public const string SelectRole = "staff.select_role";

    // Меню сотрудника зоны
    public const string ZoneQrCodes = "zone.qr_codes";
    public const string ZoneMyRole = "zone.my_role";

    // Меню сотрудника выдачи
    public const string IssuanceCheck = "issuance.check";
    public const string IssuanceConfirm = "issuance.confirm";
    public const string IssuanceConfirmYes = "issuance.confirm_yes";
    public const string IssuanceConfirmNo = "issuance.confirm_no";
    public const string IssuanceCancel = "issuance.cancel";
    public const string IssuanceCancelSubmit = "issuance.cancel_submit";

    // Меню администратора
    public const string AdminMenu = "admin.menu";
    public const string AdminEmployees = "admin.employees";
    public const string AdminEmployeeList = "admin.employee.list";
    public const string AdminEmployeeRole = "admin.employee.role";
    public const string AdminEmployeeRolePick = "admin.employee.role_pick";
    public const string AdminEmployeeZone = "admin.employee.zone";
    public const string AdminEmployeeBlock = "admin.employee.block";
    public const string AdminEmployeeUnblock = "admin.employee.unblock";

    public const string AdminActivities = "admin.activities";
    public const string AdminActivityPoints = "admin.activity.points";
    public const string AdminActivityPointsSet = "admin.activity.points_set";
    public const string AdminActivityEnable = "admin.activity.enable";
    public const string AdminActivityDisable = "admin.activity.disable";
    public const string AdminActivityQrCreate = "admin.activity.qr_create";
    public const string AdminActivityQrDisable = "admin.activity.qr_disable";
    public const string AdminActivityQrReissue = "admin.activity.qr_reissue";

    public const string AdminStocksToday = "admin.stocks_today";
    public const string AdminStocksDates = "admin.stocks_dates";
    public const string AdminStockSetQuota = "admin.stock.set_quota";
    public const string AdminStockPickProduct = "admin.stock.pick_product";
    public const string AdminStockQuotaSubmit = "admin.stock.quota_submit";

    public const string AdminReservations = "admin.reservations";
    public const string AdminIssuances = "admin.issuances";
    public const string AdminIssuanceReverse = "admin.issuance.reverse";
    public const string AdminIssuanceReverseSubmit = "admin.issuance.reverse_submit";

    public const string AdminPlayers = "admin.players";
    public const string AdminPlayerFind = "admin.player.find";
    public const string AdminPlayerAccrualHistory = "admin.player.accrual_history";
    public const string AdminPlayerReservationHistory = "admin.player.reservation_history";
    public const string AdminPlayerIssuanceHistory = "admin.player.issuance_history";
    public const string AdminPlayerBalanceAdjust = "admin.player.balance_adjust";
    public const string AdminPlayerBalanceAdjustSubmit = "admin.player.balance_adjust_submit";

    public const string AdminReports = "admin.reports";
    public const string AdminReportDaily = "admin.report.daily";
    public const string AdminReportAccrualsCsv = "admin.report.accruals_csv";
    public const string AdminReportRegistrationsCsv = "admin.report.registrations_csv";
    public const string AdminReportReservationsCsv = "admin.report.reservations_csv";
    public const string AdminReportIssuancesCsv = "admin.report.issuances_csv";
    public const string AdminReportStocksCsv = "admin.report.stocks_csv";

    // Общее
    public const string CommonMyRole = "common.my_role";
    public const string CommonBack = "common.back";
}

/// <summary>Разобранное действие кнопки: имя действия и типизированные параметры.</summary>
public sealed class BotAction
{
    public string Name { get; init; } = string.Empty;

    public int? RoleId { get; init; }
    public int? ActivityId { get; init; }
    public int? ProductId { get; init; }
    public int? QrCodeId { get; init; }
    public int? IssuanceId { get; init; }
    public long? StaffVkUserId { get; init; }
    public long? PlayerVkUserId { get; init; }
    public string? BookingCode { get; init; }
    public string? DateValue { get; init; }
    public bool? Enable { get; init; }

    /// <summary>Строит действие из корневого payload JSON (объект вида { "action": "...", ... }).</summary>
    public static BotAction? Parse(JsonDocument payload)
    {
        if (payload.RootElement.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (!payload.RootElement.TryGetProperty("action", out var actionEl) || actionEl.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var name = actionEl.GetString() ?? string.Empty;
        return new BotAction
        {
            Name = name,
            RoleId = GetInt32(payload.RootElement, "roleId"),
            ActivityId = GetInt32(payload.RootElement, "activityId"),
            ProductId = GetInt32(payload.RootElement, "productId"),
            QrCodeId = GetInt32(payload.RootElement, "qrCodeId"),
            IssuanceId = GetInt32(payload.RootElement, "issuanceId"),
            StaffVkUserId = GetInt64(payload.RootElement, "staffVkUserId"),
            PlayerVkUserId = GetInt64(payload.RootElement, "playerVkUserId"),
            BookingCode = GetString(payload.RootElement, "bookingCode"),
            DateValue = GetString(payload.RootElement, "date"),
            Enable = GetBool(payload.RootElement, "enable")
        };
    }

    private static int? GetInt32(JsonElement element, string property) =>
        element.TryGetProperty(property, out var v) && v.TryGetInt32(out var r) ? r : null;

    private static long? GetInt64(JsonElement element, string property) =>
        element.TryGetProperty(property, out var v) && v.TryGetInt64(out var r) ? r : null;

    private static string? GetString(JsonElement element, string property) =>
        element.TryGetProperty(property, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static bool? GetBool(JsonElement element, string property) =>
        element.TryGetProperty(property, out var v) && v.ValueKind == JsonValueKind.True ? true
        : element.TryGetProperty(property, out var v2) && v2.ValueKind == JsonValueKind.False ? false
        : null;
}