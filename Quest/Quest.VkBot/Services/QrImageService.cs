using QRCoder;

namespace Quest.VkBot.Services;

/// <summary>Генерация QR-изображений (PNG) и построение ссылки на Mini App из QR-токена.</summary>
public static class QrImageService
{
    /// <summary>Генерирует PNG-изображение (байты) для заданного контента.</summary>
    public static byte[] GeneratePng(string content)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.M);
        using var png = new PngByteQRCode(data);
        return png.GetGraphic(10);
    }

    /// <summary>
    /// Строит ссылку на Mini App для QR. По документации VK параметры запуска
    /// (vk_user_id, sign, ...) добавляются только при открытии через VK, поэтому
    /// QR должен вести на <c>https://vk.com/app{appId}#qr={token}</c>, а не на голый домен.
    /// Токен кладём в hash (<c>#qr=</c>) — VK сохраняет hash при запуске приложения.
    /// </summary>
    public static string BuildMiniAppQrLink(int appId, string token)
    {
        var tokenPart = Uri.EscapeDataString(token);
        return $"https://vk.com/app{appId}#qr={tokenPart}";
    }
}