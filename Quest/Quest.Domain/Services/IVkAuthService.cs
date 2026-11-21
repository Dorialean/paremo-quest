namespace Quest.Domain.Services;

public interface IVkAuthService
{
    VkLaunchIdentity VerifyLaunchParams(string launchParams);
}

/// <summary>Проверенная по подписи личность, извлечённая из параметров запуска VK Mini App.</summary>
public sealed record VkLaunchIdentity(long VkUserId, int AppId);