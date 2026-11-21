using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quest.Api.Mappers;
using Quest.Contracts.Requests;
using Quest.Contracts.Responses;
using Quest.Domain.Services;

namespace Quest.Api.Controllers;

[ApiController]
[AllowAnonymous]
public sealed class AuthController(IVkAuthService vkAuthService, IUserService userService) : ControllerBase
{
    [HttpPost(ApiEndpoints.Auth.Register)]
    [ProducesResponseType<RegisterResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        // Проверяем подписанные параметры запуска; vk_user_id принимаем только после проверки подписи.
        var vkUserId = await vkAuthService.VerifyAndGetVkUserIdAsync(
            request.AppId,
            request.VkUserId,
            request.Sign,
            request.QueryString,
            cancellationToken);

        var (user, isNew) = await userService.GetOrCreateAsync(vkUserId, cancellationToken);

        return Ok(user.ToRegisterResponse(isNew));
    }
}