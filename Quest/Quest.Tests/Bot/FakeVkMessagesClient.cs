using Quest.VkBot.Contracts;

namespace Quest.Tests.Bot;

/// <summary>Дубль <see cref="IVkMessagesClient"/>, фиксирующий отправленные сообщения (текст + клавиатуру).</summary>
public sealed class FakeVkMessagesClient : IVkMessagesClient
{
    private readonly object _lock = new();
    private readonly List<SentMessage> _messages = new();

    public IReadOnlyList<SentMessage> Messages
    {
        get
        {
            lock (_lock)
            {
                return _messages.ToList();
            }
        }
    }

    public Task SendTextAsync(long peerId, string text, BotKeyboard? keyboard, CancellationToken ct = default)
    {
        lock (_lock)
        {
            _messages.Add(new SentMessage(peerId, text, keyboard?.ToJson()));
        }

        return Task.CompletedTask;
    }

    public Task SendPhotoAsync(long peerId, string text, byte[] image, string fileName, BotKeyboard? keyboard, CancellationToken ct = default)
    {
        lock (_lock)
        {
            _messages.Add(new SentMessage(peerId, text, keyboard?.ToJson()));
        }

        return Task.CompletedTask;
    }

    public Task SendDocumentAsync(long peerId, string text, byte[] file, string fileName, CancellationToken ct = default)
    {
        lock (_lock)
        {
            _messages.Add(new SentMessage(peerId, text, null));
        }

        return Task.CompletedTask;
    }

    public string? LastText(long peerId) => Messages.LastOrDefault(m => m.PeerId == peerId)?.Text;

    public IReadOnlyList<string> Texts(long peerId) => Messages
        .Where(m => m.PeerId == peerId)
        .Select(m => m.Text)
        .ToList();

    public void Clear() => _messages.Clear();
}

/// <summary>Запись об отправленном сообщении (пеер, текст, JSON клавиатуры).</summary>
public sealed record SentMessage(long PeerId, string Text, string? KeyboardJson);