namespace Quest.Domain.Exceptions;

/// <summary>Базовое исключение предметной области.</summary>
public class DomainException(string message) : Exception(message)
{
}

/// <summary>Бизнес-правило нарушено (например, попытка повторного начисления).</summary>
public sealed class BusinessRuleException(string message) : DomainException(message)
{
}

/// <summary>Сущность не найдена.</summary>
public sealed class NotFoundException(string entity, object key) : DomainException($"'{entity}' with key '{key}' not found.")
{
}