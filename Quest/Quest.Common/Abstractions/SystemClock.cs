namespace Quest.Common.Abstractions;

public sealed class SystemClock : IClock
{
    private static readonly TimeZoneInfo MoscowTz = TimeZoneInfo.FindSystemTimeZoneById(
        OperatingSystem.IsWindows() ? "Russian Standard Time" : "Europe/Moscow");

    public DateTime UtcNow => DateTime.UtcNow;

    public DateOnly MoscowToday => ToMoscowDate(UtcNow);

    public DateOnly ToMoscowDate(DateTime utc)
    {
        var moscow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), MoscowTz);
        return DateOnly.FromDateTime(moscow);
    }
}