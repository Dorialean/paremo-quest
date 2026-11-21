namespace Quest.Domain.Exceptions;

/// <summary>Базовое исключение предметной области.</summary>
public class DomainException : Exception
{
    public DomainException(string message)
        : base(message)
    {
    }
}

/// <summary>Бизнес-правило нарушено (например, попытка повторного начисления).</summary>
public sealed class BusinessRuleException : DomainException
{
    public BusinessRuleException(string message)
        : base(message)
    {
    }
}

/// <summary>Сущность не найдена.</summary>
public sealed class NotFoundException : DomainException
{
    public NotFoundException(string entity, object key)
        : base($"'{entity}' with key '{key}' not found.")
    {
    }
}