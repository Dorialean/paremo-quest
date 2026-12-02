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
    /// QR должен вести на <c>https://vk.ru/app{appId}?qr={token}</c>, а не на голый домен.
    /// Используем актуальный домен vk.ru (он же редиректит на m.vk.ru на мобильных).
    /// Токен кладём в query (<c>?qr=</c>), а НЕ в hash: если VK по какой-то причине
    /// откроет приложение как внешнюю ссылку (<c>m.vk.ru/https://domain</c> — например,
    /// при скане «камерой историй»), query-параметры сохраняются и токен доходит до
    /// фронтенда, тогда как hash при таком редиректе теряется.
    /// </summary>
    public static string BuildMiniAppQrLink(int appId, string token)
    {
        var tokenPart = Uri.EscapeDataString(token);
        return $"https://vk.ru/app{appId}?qr={tokenPart}";
    }
}