using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.VkBot.Contracts;

namespace Quest.VkBot.Workers;

/// <summary>Периодически обрабатывает события из inbox-очереди VK-бота.
/// Захватывает батч событий, отмечает as Processing, вызывает <see cref="IBotUpdateHandler"/>
/// и в зависимости от результата отмечает Completed / Pending (для повтора) / Failed.</summary>
public sealed class VkBotInboxWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<VkBotInboxWorker> _logger;
    private readonly TimeSpan _pollInterval;

    public VkBotInboxWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<VkBotInboxWorkerOptions> options,
        ILogger<VkBotInboxWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _pollInterval = options.Value.PollInterval;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_pollInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await ProcessBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "VK inbox worker failed to process a batch.");
            }
        }
    }

    private async Task ProcessBatchAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuestContext>();
        var handler = scope.ServiceProvider.GetRequiredService<IBotUpdateHandler>();

        var staleThreshold = DateTime.UtcNow.AddSeconds(-VkBotInboxWorkerOptions.ProcessingTimeoutSeconds);

        var batch = await db.VkBotInboxEvents
            .Where(e => e.Status == VkBotInboxStatus.Pending
                        || (e.Status == VkBotInboxStatus.Processing && e.ReceivedAt < staleThreshold))
            .OrderBy(e => e.Id)
            .Take(VkBotInboxWorkerOptions.BatchSize)
            .ToListAsync(ct);

        foreach (var inboxEvent in batch)
        {
            await ProcessSingleAsync(db, handler, inboxEvent, ct);
        }
    }

    private async Task ProcessSingleAsync(
        QuestContext db,
        IBotUpdateHandler handler,
        VkBotInboxEvent inboxEvent,
        CancellationToken ct)
    {
        inboxEvent.Status = VkBotInboxStatus.Processing;
        inboxEvent.AttemptCount += 1;
        await db.SaveChangesAsync(ct);

        try
        {
            var update = VkCallbackEventDeserializer.FromPayload(inboxEvent.PayloadJson, inboxEvent.EventType, inboxEvent.EventId);
            await handler.HandleAsync(update, ct);

            inboxEvent.Status = VkBotInboxStatus.Completed;
            inboxEvent.ProcessedAt = DateTime.UtcNow;
            inboxEvent.LastError = null;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Остановка приложения — оставляем событие Processing, оно будет подхвачено по таймауту.
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "VK inbox event {EventId} handling failed.", inboxEvent.EventId);
            inboxEvent.LastError = ex.Message;
            inboxEvent.Status = inboxEvent.AttemptCount < VkBotInboxWorkerOptions.MaxRetries
                ? VkBotInboxStatus.Pending
                : VkBotInboxStatus.Failed;
        }

        await db.SaveChangesAsync(ct);
    }
}

/// <summary>Параметры воркера обработки inbox-очереди.</summary>
public sealed class VkBotInboxWorkerOptions
{
    public const string SectionName = "VkBotWorker";

    public const int BatchSize = 10;
    public const int MaxRetries = 3;
    public const int ProcessingTimeoutSeconds = 300;

    public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(2);
}

/// <summary>Десериализует сохранённый payload обратно в <see cref="VkCallbackEvent"/>.</summary>
internal static class VkCallbackEventDeserializer
{
    public static VkCallbackEvent FromPayload(string payloadJson, string eventType, string eventId)
    {
        // Важно: те же snake_case-опции, что и в контроллере. Иначе Object/Type/GroupId
        // не восстанавливаются из сохранённого payload и обработчик не видит сообщение.
        var evt = System.Text.Json.JsonSerializer.Deserialize<VkCallbackEvent>(
                      payloadJson, VkCallbackEvent.JsonOptions)
                  ?? new VkCallbackEvent { PayloadJson = payloadJson };
        evt.Type ??= eventType;
        evt.EventId ??= eventId;
        return evt;
    }
}