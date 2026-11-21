namespace Quest.VkBot.Contracts;

/// <summary>Клиент VK Messages API. Отправляет текстовые сообщения, фото и документы.</summary>
public interface IVkMessagesClient
{
    /// <summary>Отправляет текстовое сообщение с опциональной inline-клавиатурой.</summary>
    Task SendTextAsync(long peerId, string text, BotKeyboard? keyboard, CancellationToken ct = default);

    /// <summary>Отправляет сообщение с прикреплённой фотографией (и опциональной клавиатурой).</summary>
    Task SendPhotoAsync(long peerId, string text, byte[] image, string fileName, BotKeyboard? keyboard, CancellationToken ct = default);

    /// <summary>Отправляет сообщение с прикреплённым документом.</summary>
    Task SendDocumentAsync(long peerId, string text, byte[] file, string fileName, CancellationToken ct = default);
}