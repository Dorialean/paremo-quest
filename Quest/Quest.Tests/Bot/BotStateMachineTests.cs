using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Security;
using Quest.VkBot.Contracts;
using Quest.VkBot.State;

namespace Quest.Tests.Bot;

/// <summary>
/// Детерминированный конечный автомат бота: /start → PIN → выбор роли → меню.
/// Не требует реальной сети VK: используется <see cref="FakeVkMessagesClient"/> и FakeClock.
/// </summary>
public sealed class BotStateMachineTests : IAsyncLifetime
{
    private readonly BotTestHarness _harness = new();

    public Task InitializeAsync() => _harness.InitializeAsync();
    public Task DisposeAsync() => _harness.DisposeAsync();

    private const long VkUserId = 111111L;

    private async Task SendTextAsync(string text) => await _harness.Handler!.HandleAsync(BotTestHarness.TextEvent(VkUserId, text));
    private async Task SendActionAsync(object payload) => await _harness.Handler!.HandleAsync(BotTestHarness.ActionEvent(VkUserId, payload));

    private static object SelectRole(int roleId) => new { action = BotActions.SelectRole, roleId };

    private async Task RunStartThenPinAsync()
    {
        await SendTextAsync("/start");
        await SendTextAsync(BotTestHarness.KnownPin);
    }

    private async Task<BotConversation> ConversationAsync() =>
        (await _harness.Context!.BotConversations.SingleAsync(c => c.VkUserId == VkUserId));

    // --- /start → WaitingForPin ---
    [SkippableFact]
    public async Task Start_NewUser_PromptsForPin_AndSetsWaitingForPin()
    {
        Skip.IfNot(Integrations.PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        await SendTextAsync("/start");

        (await ConversationAsync()).State.Should().Be(BotConversationState.WaitingForPin);
        _harness.Messages.LastText(VkUserId).Should().Be("Введите PIN-код");
    }

    // --- wrong PIN → stays WaitingForPin ---
    [SkippableFact]
    public async Task WrongPin_RepliesIncorrect_AndStaysWaitingForPin()
    {
        Skip.IfNot(Integrations.PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        await SendTextAsync("/start");
        await SendTextAsync("0000");

        (await ConversationAsync()).State.Should().Be(BotConversationState.WaitingForPin);
        _harness.Messages.LastText(VkUserId).Should().Be("Код некорректен");
    }

    // --- correct PIN → WaitingForRole, reply with role keyboard ---
    [SkippableFact]
    public async Task CorrectPin_TransitionsToWaitingForRole_AndShowsRoleMenu()
    {
        Skip.IfNot(Integrations.PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        await SendTextAsync("/start");
        await SendTextAsync(BotTestHarness.KnownPin);

        (await ConversationAsync()).State.Should().Be(BotConversationState.WaitingForRole);
        _harness.Messages.LastText(VkUserId).Should().Be("Моя роль в проекте");
        _harness.Messages.Messages.LastOrDefault(m => m.PeerId == VkUserId)!.KeyboardJson.Should().NotBeNullOrWhiteSpace();
    }

    // --- select ZoneStaff → role 2 + StaffProfile; menu shown ---
    [SkippableFact]
    public async Task SelectZoneStaff_AssignsRole2_CreatesStaffProfile_ShowsMenu()
    {
        Skip.IfNot(Integrations.PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        await RunStartThenPinAsync();
        await SendActionAsync(SelectRole(RoleIds.ZoneStaff));

        var user = await _harness.Context!.Users.Include(u => u.UsersToRoles).Include(u => u.StaffProfile)
            .SingleAsync(u => u.VkId == VkUserId);
        user.UsersToRoles.Select(ur => ur.RoleId).Should().Contain(RoleIds.ZoneStaff);
        user.StaffProfile.Should().NotBeNull();
        user.StaffProfile!.Status.Should().Be(StaffStatus.Active);
        _harness.Messages.LastText(VkUserId).Should().Be("Меню сотрудника зоны");
        (await ConversationAsync()).State.Should().Be(BotConversationState.None);
    }

    // --- select IssuanceStaff → role 3 ---
    [SkippableFact]
    public async Task SelectIssuanceStaff_AssignsRole3()
    {
        Skip.IfNot(Integrations.PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        await RunStartThenPinAsync();
        await SendActionAsync(SelectRole(RoleIds.IssuanceStaff));

        var user = await _harness.Context!.Users.Include(u => u.UsersToRoles).SingleAsync(u => u.VkId == VkUserId);
        user.UsersToRoles.Select(ur => ur.RoleId).Should().Contain(RoleIds.IssuanceStaff);
        _harness.Messages.LastText(VkUserId).Should().Be("Меню сотрудника выдачи");
    }

    // --- select Administrator → role 4 ---
    [SkippableFact]
    public async Task SelectAdministrator_AssignsRole4()
    {
        Skip.IfNot(Integrations.PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        await RunStartThenPinAsync();
        await SendActionAsync(SelectRole(RoleIds.Administrator));

        var user = await _harness.Context!.Users.Include(u => u.UsersToRoles).SingleAsync(u => u.VkId == VkUserId);
        user.UsersToRoles.Select(ur => ur.RoleId).Should().Contain(RoleIds.Administrator);
        _harness.Messages.LastText(VkUserId).Should().Be("Меню администратора");
    }

    // --- repeated /start with existing active staff role → shows menu (State=None) ---
    [SkippableFact]
    public async Task RepeatStart_ExistingActiveStaff_ShowsMenuWithoutPin()
    {
        Skip.IfNot(Integrations.PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        await RunStartThenPinAsync();
        await SendActionAsync(SelectRole(RoleIds.ZoneStaff));

        _harness.Messages.Clear();
        await SendTextAsync("/start");

        _harness.Messages.LastText(VkUserId).Should().Be("Меню сотрудника зоны");
        (await ConversationAsync()).State.Should().Be(BotConversationState.None);
    }

    // --- blocked staff → «Доступ заблокирован...» ---
    [SkippableFact]
    public async Task Start_BlockedStaff_ShowsAccessBlocked()
    {
        Skip.IfNot(Integrations.PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        await RunStartThenPinAsync();
        await SendActionAsync(SelectRole(RoleIds.IssuanceStaff));

        var user = await _harness.Context!.Users.Include(u => u.StaffProfile).SingleAsync(u => u.VkId == VkUserId);
        user.StaffProfile!.Status = StaffStatus.Blocked;
        await _harness.Context.SaveChangesAsync();

        _harness.Messages.Clear();
        await SendTextAsync("/start");

        _harness.Messages.LastText(VkUserId).Should().Be("Доступ заблокирован. Обратитесь к администратору.");
    }

    // --- role conflict: second staff role replaces previous (no two staff roles) ---
    [SkippableFact]
    public async Task SelectingSecondRole_ReplacesPrevious_NoTwoStaffRoles()
    {
        Skip.IfNot(Integrations.PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        await RunStartThenPinAsync();
        await SendActionAsync(SelectRole(RoleIds.ZoneStaff));
        await SendActionAsync(SelectRole(RoleIds.Administrator));

        var user = await _harness.Context!.Users.Include(u => u.UsersToRoles).SingleAsync(u => u.VkId == VkUserId);
        var staffRoles = user.UsersToRoles.Select(ur => ur.RoleId).Where(r => r is RoleIds.ZoneStaff or RoleIds.IssuanceStaff or RoleIds.Administrator).ToList();
        staffRoles.Should().ContainSingle().Which.Should().Be(RoleIds.Administrator);
        _harness.Messages.LastText(VkUserId).Should().Be("Меню администратора");
    }

    // --- PIN lockout after 5 wrong attempts ---
    [SkippableFact]
    public async Task FiveWrongPins_LocksOut_RepliesLockoutMessage()
    {
        Skip.IfNot(Integrations.PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        await SendTextAsync("/start");

        for (var i = 0; i < 4; i++)
        {
            await SendTextAsync("wrong");
        }

        await SendTextAsync("wrong"); // 5-я попытка
        var last = _harness.Messages.LastText(VkUserId);
        last.Should().Contain("Слишком много попыток. Попробуйте позже.");

        var conv = await ConversationAsync();
        conv.LockedUntil.Should().NotBeNull();
        conv.FailedPinAttempts.Should().Be(0);
    }
}