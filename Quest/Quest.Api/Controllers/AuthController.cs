using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quest.Api.Security;
using Quest.Contracts.Requests;
using Quest.Contracts.Responses;
using Quest.Domain.Services;

namespace Quest.Api.Controllers;

[ApiController]
[AllowAnonymous]
public sealed class AuthController(
    IVkAuthService vkAuthService,
    IUserService userService,
    IPlayerTokenService playerTokenService) : ControllerBase
{
    [HttpPost(ApiEndpoints.Auth.Register)]
    [ProducesResponseType<RegisterResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        // Проверяем подписанные параметры запуска; vk_user_id берём только после проверки подписи.
        var identity = vkAuthService.VerifyLaunchParams(request.LaunchParams);

        // Получение-или-создание игрока + гарантированное назначение роли «Пользователь».
        var (user, isNew) = await userService.GetOrCreateAsync(identity.VkUserId, cancellationToken);

        var (accessToken, expiresAt) = playerTokenService.CreateToken(user);

        return Ok(new RegisterResponse(
            accessToken,
            expiresAt,
            user.Id,
            user.VkId,
            user.Balance,
            isNew,
            user.RegisteredAt));
    }
}