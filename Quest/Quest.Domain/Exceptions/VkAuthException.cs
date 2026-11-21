namespace Quest.Domain.Exceptions;

/// <summary>Проверка подписи параметров запуска ВК не прошла.</summary>
public sealed class VkAuthException : DomainException
{
    public VkAuthException(string message)
        : base(message)
    {
    }
}