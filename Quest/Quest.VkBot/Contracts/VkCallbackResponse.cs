namespace Quest.VkBot.Contracts;

/// <summary>Ответ на Callback-запрос VK. Для обработанных событий VK ожидает ответ "ok".</summary>
public static class VkCallbackResponse
{
    public const string Ok = "ok";
    public const string ConfirmationSuccess = "ok";
}