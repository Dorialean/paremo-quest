namespace Quest.Domain.Exceptions;

/// <summary>Базовое исключение предметной области.</summary>
public class DomainException(string message, string code = "") : Exception(message)
{
    /// <summary>Машинный код ошибки (пустая строка, если не задан).</summary>
    public string Code { get; } = code;
}

/// <summary>Бизнес-правило нарушено (например, попытка повторного начисления).</summary>
public sealed class BusinessRuleException(string message) : DomainException(message)
{
}

/// <summary>Сущность не найдена.</summary>
public sealed class NotFoundException(string entity, object key) : DomainException($"'{entity}' with key '{key}' not found.")
{
}