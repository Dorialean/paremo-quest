namespace Quest.Domain.Exceptions;

/// <summary>Проверка подписи параметров запуска ВК не прошла.</summary>
public sealed class VkAuthException(string message) : DomainException(message)
{
}