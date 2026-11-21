namespace Quest.VkBot.Contracts;

/// <summary>Центральный контракт обработки событий VK. Реализуется следующим заданием
/// (диалоговые машины и меню: /start, PIN-код, роли, меню сотрудника).
/// Расширение: инбокс-воркер вызывает этот интерфейс для каждого события.</summary>
public interface IBotUpdateHandler
{
    /// <summary>Обрабатывает одно событие VK.</summary>
    /// <param name="update">Событие Callback API из inbox-очереди.</param>
    /// <param name="ct">Токен отмены.</param>
    Task HandleAsync(VkCallbackEvent update, CancellationToken ct = default);
}