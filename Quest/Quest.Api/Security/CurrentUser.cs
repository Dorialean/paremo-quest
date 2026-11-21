namespace Quest.Api.Security;

/// <summary>Контракт текущего аутентифицированного пользователя.
/// Поля берутся ТОЛЬКО из проверенных JWT-claims, никогда из доверенного заголовка.</summary>
public interface ICurrentUser
{
    int UserId { get; }

    long VkUserId { get; }
}

/// <summary>Текущий пользователь, полученный из claims аутентифицированного JWT.</summary>
public sealed class HttpCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpCurrentUser(IHttpContextAccessor accessor) => _httpContextAccessor = accessor;

    public int UserId => ReadInt("sub");

    public long VkUserId => ReadLong("vk_user_id");

    private string? GetClaim(string type) =>
        _httpContextAccessor.HttpContext?.User?.FindFirst(type)?.Value;

    private int ReadInt(string type) => int.TryParse(GetClaim(type), out var v) ? v : 0;

    private long ReadLong(string type) => long.TryParse(GetClaim(type), out var v) ? v : 0;
}