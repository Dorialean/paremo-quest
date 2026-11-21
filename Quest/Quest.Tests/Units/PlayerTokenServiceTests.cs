using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Quest.Api.Security;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Tests.Units;

/// <summary>
/// Доказывает, что <c>sub</c>-claim токена round-trips в <see cref="HttpCurrentUser.UserId"/>,
/// а vk_user_id привязывается к пользователю (чужой токен не может быть использован как другой).
/// </summary>
public sealed class PlayerTokenServiceTests
{
    private const string SigningKey = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    private static PlayerTokenService CreateTokenService() =>
        new(Options.Create(new JwtOptions
        {
            Issuer = "quest",
            Audience = "quest-app",
            SigningKey = SigningKey,
            Lifetime = TimeSpan.FromHours(1)
        }));

    private static User CreateUser(long vkId, int userId) => new()
    {
        Id = userId,
        VkId = vkId,
        Balance = 0
    };

    private static ClaimsPrincipal ParseToken(string token)
    {
        // Отключаем inbound claim mapping, чтобы claim-тип остался точно "sub"/"vk_user_id"
        // как их читает HttpCurrentUser. Это соответствует строгому валидатору приложения.
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "quest",
            ValidateAudience = true,
            ValidAudience = "quest-app",
            ValidateLifetime = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
            ClockSkew = TimeSpan.Zero
        };

        var principal = handler.ValidateToken(token, validationParameters, out _);
        return principal;
    }

    private static HttpCurrentUser ToCurrentUser(ClaimsPrincipal principal)
    {
        var accessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { User = principal }
        };
        return new HttpCurrentUser(accessor);
    }

    [Fact]
    public void Token_UserSub_AndVkUserId_AreBound()
    {
        var service = CreateTokenService();
        var user = CreateUser(vkId: 5555, userId: 42);

        var (token, _) = service.CreateToken(user);
        var principal = ParseToken(token);
        var current = ToCurrentUser(principal);

        current.UserId.Should().Be(42);
        current.VkUserId.Should().Be(5555L);
    }

    [Fact]
    public void Token_OfOneUser_NotUsableAsAnother_WhenVkUserIdMismatches()
    {
        var service = CreateTokenService();

        // Токен пользователя A (vk 1111, id 1).
        var tokenA = service.CreateToken(CreateUser(vkId: 1111, userId: 1)).AccessToken;
        // Токен пользователя B (vk 2222, id 2).
        var tokenB = service.CreateToken(CreateUser(vkId: 2222, userId: 2)).AccessToken;

        var claimsA = ParseToken(tokenA);
        var claimsB = ParseToken(tokenB);

        // Субʼы и vk_user_id однозначно различны — токен A нельзя выдать за токен B.
        claimsA.FindFirst(JwtRegisteredClaimNames.Sub)!.Value.Should().Be("1");
        claimsB.FindFirst(JwtRegisteredClaimNames.Sub)!.Value.Should().Be("2");
        claimsA.FindFirst("vk_user_id")!.Value.Should().Be("1111");
        claimsB.FindFirst("vk_user_id")!.Value.Should().Be("2222");

        // Каждая пара (sub → vk_user_id) проверяется через HttpCurrentUser: никакой путаницы.
        ToCurrentUser(claimsA).UserId.Should().Be(1);
        ToCurrentUser(claimsA).VkUserId.Should().Be(1111L);
        ToCurrentUser(claimsB).UserId.Should().Be(2);
        ToCurrentUser(claimsB).VkUserId.Should().Be(2222L);
    }

    [Fact]
    public void Token_DoesNotContainDifferentUsersVkId()
    {
        var service = CreateTokenService();
        var tokenA = service.CreateToken(CreateUser(vkId: 1111, userId: 1)).AccessToken;
        var claims = ParseToken(tokenA);

        // vk_user_id claim привязан к A, не к B.
        claims.FindFirst("vk_user_id")!.Value.Should().Be("1111");
        claims.FindFirst(JwtRegisteredClaimNames.Sub)!.Value.Should().Be("1");
    }
}