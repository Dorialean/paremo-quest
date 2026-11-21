namespace Quest.Common.Abstractions;

/// <summary>Абстрактные часы для тестирования времени (в т.ч. дня по Москве).</summary>
public interface IClock
{
    DateTime UtcNow { get; }

    /// <summary>Текущий день по Москве (UTC+3).</summary>
    DateOnly MoscowToday { get; }

    /// <summary>Преобразует момент времени из UTC в дату по Москве (UTC+3).</summary>
    DateOnly ToMoscowDate(DateTime utc);
}