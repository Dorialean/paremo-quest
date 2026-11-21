using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Quest.Common.Abstractions;
using Quest.Dal.Contexts.Quest;
using Quest.Domain.Security;
using Quest.Domain.Services;
using Quest.Tests.Helpers;
using Quest.Tests.Integrations;
using Quest.VkBot.Configuration;
using Quest.VkBot.Contracts;
using Quest.VkBot.Handlers;
using Quest.VkBot.Services;
using Quest.VkBot.State;

namespace Quest.Tests.Bot;

/// <summary>
/// Собирает <see cref="BotUpdateHandler"/> с реальными сервисами против свежего <see cref="QuestContext"/>
/// (с общей строкой подключения), дублируя реальный Composition Root бота, но подменяя сетевой
/// <see cref="IVkMessagesClient"/> фейком. PIN-код настраивается известным хэшем.
/// </summary>
public sealed class BotTestHarness : IAsyncLifetime
{
    private readonly PostgreSqlTestDatabase _db = new();

    public FakeClock Clock { get; } = new();
    public FakeVkMessagesClient Messages { get; } = new();
    public QuestContext? Context { get; private set; }
    public BotUpdateHandler? Handler { get; private set; }
    public string PinHash { get; private set; } = null!;

    public const string KnownPin = "1234";
    public const long ConfigGroupId = 987654;

    public async Task InitializeAsync()
    {
        await _db.InitializeAsync();
        Clock.UtcNow = DateTime.UtcNow;

        PinHash = HashPin(KnownPin);
        Context = _db.CreateContext();

        var audit = new AuditService(Context, Clock);
        var userService = new UserService(Context);
        var staffAccess = new StaffAccessService(Context);
        var accrual = new AccrualService(Context, Clock);
        var bookingPayload = new BookingQrPayloadBuilder();

        var staffRegistration = new StaffRegistrationService(Context, userService, audit, Clock);
        var staffAdministration = new StaffAdministrationService(Context, audit, staffAccess);
        var activityAdministration = new ActivityAdministrationService(Context, audit, staffAccess);
        var stockAdministration = new StockAdministrationService(Context, audit, staffAccess);
        var issuanceAdministration = new IssuanceAdministrationService(Context, bookingPayload);
        var playerAdministration = new PlayerAdministrationService(Context, Clock, audit, accrual, staffAccess);
        var reportService = new ReportService(Context, Clock);
        var issuanceService = new IssuanceService(Context, Clock, audit, bookingPayload);

        var options = Options.Create(new VkBotOptions
        {
            GroupId = ConfigGroupId,
            CallbackSecret = "callback-secret",
            ConfirmationCode = "code",
            AccessToken = "token",
            ApiVersion = "5.199",
            PinHash = PinHash,
            MiniAppUrl = "https://mini.app"
        });

        Handler = new BotUpdateHandler(
            Context,
            new BotConversationStore(Context),
            Messages,
            options,
            new PinVerifier(),
            Clock,
            staffAccess,
            staffRegistration,
            staffAdministration,
            activityAdministration,
            stockAdministration,
            issuanceAdministration,
            playerAdministration,
            reportService,
            issuanceService,
            NullLogger<BotUpdateHandler>.Instance);
    }

    public async Task DisposeAsync()
    {
        if (Context is not null)
        {
            await Context.DisposeAsync();
        }
    }

    /// <summary>Создаёт событие с текстом (state flow: /start, plain text и т.п.).</summary>
    public static VkCallbackEvent TextEvent(long fromId, string text) =>
        Build(fromId, text, null);

    /// <summary>Создаёт событие с нажатием кнопки (payload).</summary>
    public static VkCallbackEvent ActionEvent(long fromId, object payloadObject) =>
        Build(fromId, null, JsonSerializer.Serialize(payloadObject));

    private static VkCallbackEvent Build(long fromId, string? text, string? payload)
    {
        using var doc = JsonDocument.Parse(BuildObjectJson(fromId, text, payload));
        return new VkCallbackEvent
        {
            Type = "message_new",
            GroupId = ConfigGroupId,
            Object = doc.RootElement.Clone()
        };
    }

    private static string BuildObjectJson(long fromId, string? text, string? payload)
    {
        var message = new Dictionary<string, object?> { ["from_id"] = fromId, ["text"] = text ?? string.Empty };
        var obj = new Dictionary<string, object?>
        {
            ["message"] = message
        };

        if (payload is not null)
        {
            obj["payload"] = payload;
        }

        return JsonSerializer.Serialize(obj);
    }

    private static string HashPin(string pin)
    {
        var hasher = new PasswordHasher<object>();
        return hasher.HashPassword(new object(), pin);
    }
}