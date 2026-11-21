using Quest.Common.Abstractions;

namespace Quest.Tests.Helpers;

/// <summary>Контролируемая реализация <see cref="IClock"/> для детерминированных тестов времени.</summary>
public sealed class FakeClock : IClock
{
    private static readonly TimeZoneInfo MoscowTz = TimeZoneInfo.FindSystemTimeZoneById(
        OperatingSystem.IsWindows() ? "Russian Standard Time" : "Europe/Moscow");

    public FakeClock(DateTime? utcNow = null)
    {
        UtcNow = utcNow ?? DateTime.UtcNow;
    }

    public DateTime UtcNow { get; set; }

    public DateOnly MoscowToday => ToMoscowDate(UtcNow);

    public DateOnly ToMoscowDate(DateTime utc)
    {
        var moscow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), MoscowTz);
        return DateOnly.FromDateTime(moscow);
    }

    /// <summary>Сдвигает контрольное время вперёд.</summary>
    public void Advance(TimeSpan delta) => UtcNow = UtcNow.Add(delta);
}