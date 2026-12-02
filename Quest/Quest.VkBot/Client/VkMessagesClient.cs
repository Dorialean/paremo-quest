using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Quest.VkBot.Configuration;
using Quest.VkBot.Contracts;

namespace Quest.VkBot.Client;

/// <summary>Клиент VK Messages API на типизированном <see cref="HttpClient"/>.
/// Все вызовы идут через <c>https://api.vk.com/method/...</c> с access_token и версией API.
/// Для фото и документов выполняется загрузка на upload-сервер + сохранение + attachments.</summary>
public sealed class VkMessagesClient : IVkMessagesClient
{
    private readonly HttpClient _http;
    private readonly VkBotOptions _options;
    private readonly ILogger<VkMessagesClient> _logger;

    public VkMessagesClient(HttpClient http, IOptions<VkBotOptions> options, ILogger<VkMessagesClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task SendTextAsync(long peerId, string text, BotKeyboard? keyboard, CancellationToken ct = default)
    {
        var form = new Dictionary<string, string>
        {
            ["peer_id"] = peerId.ToString(),
            ["message"] = text,
            ["random_id"] = NewRandomId()
        };

        if (keyboard is not null)
        {
            form["keyboard"] = keyboard.ToJson();
        }

        await CallMethodAsync("messages.send", form, ct).ConfigureAwait(false);
    }

    public async Task SendPhotoAsync(long peerId, string text, byte[] image, string fileName, BotKeyboard? keyboard, CancellationToken ct = default)
    {
        var uploadUrl = await GetMessagesUploadServerAsync(peerId, "photo", ct).ConfigureAwait(false);
        var (server, photo, hash) = await UploadFileAsync(uploadUrl, "photo", fileName, image, "photo", ct).ConfigureAwait(false);

        var saveForm = new Dictionary<string, string>
        {
            ["server"] = server,
            ["photo"] = photo,
            ["hash"] = hash
        };

        using var saveJson = await CallMethodJsonAsync("photos.save", saveForm, ct).ConfigureAwait(false);
        var ownerId = saveJson.RootElement[0].GetProperty("owner_id").GetInt64();
        var photoId = saveJson.RootElement[0].GetProperty("id").GetInt64();

        await SendWithAttachmentAsync(peerId, text, $"photo{ownerId}_{photoId}", keyboard, ct).ConfigureAwait(false);
    }

    public async Task SendDocumentAsync(long peerId, string text, byte[] file, string fileName, CancellationToken ct = default)
    {
        var uploadUrl = await GetDocumentsUploadServerAsync(peerId, "doc", ct).ConfigureAwait(false);
        var uploadedFrame = await UploadFileAsync(uploadUrl, "file", fileName, file, "doc", ct).ConfigureAwait(false);

        var saveForm = new Dictionary<string, string> { ["file"] = uploadedFrame.Photo };
        using var saveJson = await CallMethodJsonAsync("docs.save", saveForm, ct).ConfigureAwait(false);
        var doc = saveJson.RootElement[0];
        var ownerId = doc.GetProperty("owner_id").GetInt64();
        var docId = doc.GetProperty("id").GetInt64();

        await SendWithAttachmentAsync(peerId, text, $"doc{ownerId}_{docId}", null, ct).ConfigureAwait(false);
    }

    private async Task SendWithAttachmentAsync(long peerId, string text, string attachment, BotKeyboard? keyboard, CancellationToken ct)
    {
        var form = new Dictionary<string, string>
        {
            ["peer_id"] = peerId.ToString(),
            ["message"] = text,
            ["attachment"] = attachment,
            ["random_id"] = NewRandomId()
        };

        if (keyboard is not null)
        {
            form["keyboard"] = keyboard.ToJson();
        }

        await CallMethodAsync("messages.send", form, ct).ConfigureAwait(false);
    }

    private async Task<string> GetMessagesUploadServerAsync(long peerId, string type, CancellationToken ct)
    {
        var form = new Dictionary<string, string>
        {
            ["peer_id"] = peerId.ToString(),
            ["type"] = type
        };

        using var json = await CallMethodJsonAsync("photos.getMessagesUploadServer", form, ct).ConfigureAwait(false);
        return json.RootElement.GetProperty("upload_url").GetString()!;
    }

    private async Task<string> GetDocumentsUploadServerAsync(long peerId, string type, CancellationToken ct)
    {
        var form = new Dictionary<string, string>
        {
            ["peer_id"] = peerId.ToString(),
            ["type"] = type
        };

        using var json = await CallMethodJsonAsync("docs.getMessagesUploadServer", form, ct).ConfigureAwait(false);
        return json.RootElement.GetProperty("upload_url").GetString()!;
    }

    private Task<(string Server, string Photo, string Hash)> UploadFileAsync(
        string uploadUrl, string fieldName, string fileName, byte[] content, string type, CancellationToken ct)
    {
        using var multipart = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(content);
        multipart.Add(fileContent, fieldName, fileName);
        return UploadCoreAsync(uploadUrl, multipart, type, ct);
    }

    private async Task<(string Server, string Photo, string Hash)> UploadCoreAsync(
        string uploadUrl, MultipartFormDataContent multipart, string type, CancellationToken ct)
    {
        using var resp = await _http.PostAsync(uploadUrl, multipart, ct).ConfigureAwait(false);
        var body = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        using var json = JsonDocument.Parse(body);
        var root = json.RootElement;
        var server = root.TryGetProperty("server", out var s) ? s.GetString() ?? "" : "";
        var photo = root.TryGetProperty("photo", out var p) ? p.GetString() ?? "" : "";
        var hash = root.TryGetProperty("hash", out var h) ? h.GetString() ?? "" : "";
        return (server, photo, hash);
    }

    /// <summary>Вызывает VK-метод с form-urlencoded параметрами и проверяет наличие ошибки в ответе.</summary>
    private async Task CallMethodAsync(string method, Dictionary<string, string> parameters, CancellationToken ct)
    {
        var request = BuildRequest(method, parameters);
        using var resp = await _http.PostAsync(request.Uri, request.Form, ct).ConfigureAwait(false);
        var body = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        EnsureNoError(body);
    }

    /// <summary>Вызывает VK-метод и возвращает JSON-документ ответа (ветку "response").</summary>
    private async Task<JsonDocument> CallMethodJsonAsync(string method, Dictionary<string, string> parameters, CancellationToken ct)
    {
        var request = BuildRequest(method, parameters);
        using var resp = await _http.PostAsync(request.Uri, request.Form, ct).ConfigureAwait(false);
        var body = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        var doc = JsonDocument.Parse(body);
        EnsureNoError(doc);
        return doc;
    }

    /// <summary>VK требует random_id как целое (int32), не строку-GUID. Ноль недопустим —
    /// генерируем ненулевое положительное значение в диапазоне int32.</summary>
    private static string NewRandomId()
    {
        var value = Random.Shared.Next(1, int.MaxValue);
        return value.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    private (string Uri, FormUrlEncodedContent Form) BuildRequest(string method, Dictionary<string, string> parameters)
    {
        var form = new Dictionary<string, string>(parameters)
        {
            ["access_token"] = _options.AccessToken,
            ["v"] = _options.ApiVersion
        };

        return ($"method/{method}", new FormUrlEncodedContent(form));
    }

    private void EnsureNoError(string body)
    {
        using var doc = JsonDocument.Parse(body);
        EnsureNoError(doc);
    }

    private static void EnsureNoError(JsonDocument doc)
    {
        if (doc.RootElement.TryGetProperty("error", out var error))
        {
            var code = error.TryGetProperty("error_code", out var c) ? c.GetInt32() : 0;
            var msg = error.TryGetProperty("error_msg", out var m) ? m.GetString() : error.GetRawText();
            throw new InvalidOperationException($"VK API error {code}: {msg}");
        }
    }
}