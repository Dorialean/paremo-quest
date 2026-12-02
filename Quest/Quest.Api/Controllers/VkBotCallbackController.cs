using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.VkBot.Configuration;
using Quest.VkBot.Contracts;

namespace Quest.Api.Controllers;

/// <summary>Принимает Callback API VK. Подтверждает адрес сервера, проверяет секрет сообщества
/// и складывает события в inbox-очередь (без какой-либо диалоговой логики).</summary>
[ApiController]
[AllowAnonymous]
public sealed class VkBotCallbackController(
    IOptions<VkBotOptions> options,
    QuestContext db,
    ILogger<VkBotCallbackController> logger) : ControllerBase
{
    private const string ConfirmationType = "confirmation";
    private const string MessageNewType = "message_new";

    // VK Callback API присылает поля в snake_case (type, group_id, event_id, secret, object).
    // По умолчанию System.Text.Json сравнивает имена регистрозависимо и без snake_case,
    // поэтому без этих опций поля не связываются с C#-свойствами (evt.Type == null).
    private static readonly JsonSerializerOptions CallbackJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };

    [HttpPost(ApiEndpoints.VkBot.Callback)]
    public async Task<IActionResult> Handle(CancellationToken ct)
    {
        string rawBody;
        using (var reader = new StreamReader(Request.Body, Encoding.UTF8))
        {
            rawBody = await reader.ReadToEndAsync(ct);
        }

        VkCallbackEvent? evt;
        try
        {
            evt = JsonSerializer.Deserialize<VkCallbackEvent>(rawBody, CallbackJsonOptions);
        }
        catch (JsonException)
        {
            // Невалидный JSON — не процессорум и отвечаем ok (VK не должен зацикливаться на ошибках).
            logger.LogWarning("VK callback: malformed JSON body.");
            return Ok(VkCallbackResponse.Ok);
        }

        if (evt is null)
        {
            return Ok(VkCallbackResponse.Ok);
        }

        // Подтверждение адреса callback-сервера. VK присылает запрос confirmation БЕЗ поля secret,
        // поэтому этот блок обрабатывается ДО проверки секрета (иначе вернули бы 401 вместо кода).
        if (evt.Type == ConfirmationType)
        {
            if (evt.GroupId != options.Value.GroupId)
            {
                logger.LogWarning("VK callback: group id mismatch during confirmation.");
                return Unauthorized();
            }

            return Content(options.Value.ConfirmationCode, "text/plain");
        }

        // Проверка источника события — секрет должен полностью совпасть (constant-time).
        var callbackSecret = options.Value.CallbackSecret;
        if (!string.IsNullOrEmpty(callbackSecret)
            && !FixedTimeEquals(callbackSecret, evt.Secret ?? string.Empty))
        {
            logger.LogWarning("VK callback: secret mismatch, event ignored.");
            return Unauthorized();
        }

        // Группа должна совпадать для всех остальных событий.
        if (evt.GroupId != options.Value.GroupId)
        {
            logger.LogWarning("VK callback: group id mismatch, event ignored.");
            return Unauthorized();
        }

        if (evt.Type == MessageNewType)
        {
            await EnqueueAsync(evt, rawBody, ct);
        }
        else
        {
            logger.LogInformation("VK callback: ignoring type {Type}.", evt.Type);
        }

        return Ok(VkCallbackResponse.Ok);
    }

    private async Task EnqueueAsync(VkCallbackEvent evt, string rawBody, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(evt.EventId))
        {
            logger.LogWarning("VK callback: message_new without event_id, ignored.");
            return;
        }

        var inbox = new VkBotInboxEvent
        {
            EventId = evt.EventId,
            EventType = evt.Type ?? string.Empty,
            PayloadJson = evt.PayloadJson ?? rawBody,
            Status = VkBotInboxStatus.Pending,
            ReceivedAt = DateTime.UtcNow
        };

        db.VkBotInboxEvents.Add(inbox);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Повторная доставка VK: EventId уже существует — идемпотентно игнорируем.
            logger.LogInformation("VK callback: duplicate event {EventId} ignored.", evt.EventId);
        }
    }

    private static bool FixedTimeEquals(string a, string b)
    {
        var aa = Encoding.UTF8.GetBytes(a);
        var bb = Encoding.UTF8.GetBytes(b);
        return CryptographicOperations.FixedTimeEquals(aa, bb);
    }
}