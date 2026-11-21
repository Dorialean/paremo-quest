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

    /// <summary>Строит ссылку Mini App с параметром qr: <c>{miniAppUrl}?qr={token}</c>.</summary>
    public static string BuildMiniAppQrLink(string miniAppUrl, string token)
    {
        var baseUrl = miniAppUrl.TrimEnd('/');
        return $"{baseUrl}?qr={Uri.EscapeDataString(token)}";
    }
}