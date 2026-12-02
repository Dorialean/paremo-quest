namespace Quest.VkBot.Configuration;

/// <summary>Параметры VK-бота: группа, ключи доступа, секреты Callback API и адрес Mini App.</summary>
public sealed class VkBotOptions
{
    public const string SectionName = "VkBot";

    public long GroupId { get; set; }
    public string CallbackSecret { get; set; } = null!;
    public string ConfirmationCode { get; set; } = null!;
    public string AccessToken { get; set; } = null!;
    public string ApiVersion { get; set; } = null!;
    public string PinHash { get; set; } = null!;

    /// <summary>Базовый URL Mini App (для построения ссылок из QR-токенов); из конфигурации, не из кода.</summary>
    public string MiniAppUrl { get; set; } = null!;

    /// <summary>ID приложения VK — для построения QR-ссылок вида https://vk.com/app{AppId}?qr=...</summary>
    public int AppId { get; set; }
}