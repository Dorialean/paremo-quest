using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Api.Security;

public interface IPlayerTokenService
{
    (string AccessToken, DateTime ExpiresAt) CreateToken(User user);
}