using Quest.Contracts.Responses;

namespace Quest.Api.Infrastructure;

/// <summary>Маркер текущего пользователя, получаемый из заголовка x-vk-user-id
/// (устанавливается Mini App после успешной авторизации и проверки подписи).</summary>
public sealed class CurrentUser
{
    public int UserId { get; set; }
}