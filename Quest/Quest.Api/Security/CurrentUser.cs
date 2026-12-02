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

    // Важно: JwtBearer по умолчанию включает MapInboundClaims и переименовывает
    // "sub" в ClaimTypes.NameIdentifier. Поэтому ищем оба варианта, иначе UserId == 0.
    public int UserId => ReadInt("sub", System.Security.Claims.ClaimTypes.NameIdentifier);

    public long VkUserId => ReadLong("vk_user_id");

    private string? GetClaim(params string[] types)
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user is null)
        {
            return null;
        }

        foreach (var type in types)
        {
            var value = user.FindFirst(type)?.Value;
            if (!string.IsNullOrEmpty(value))
            {
                return value;
            }
        }

        return null;
    }

    private int ReadInt(params string[] types) => int.TryParse(GetClaim(types), out var v) ? v : 0;

    private long ReadLong(params string[] types) => long.TryParse(GetClaim(types), out var v) ? v : 0;
}