namespace Quest.Common.Abstractions;

public sealed class SystemClock : IClock
{
    private static readonly TimeZoneInfo MoscowTz = TimeZoneInfo.FindSystemTimeZoneById(
        OperatingSystem.IsWindows() ? "Russian Standard Time" : "Europe/Moscow");

    public DateTime UtcNow => DateTime.UtcNow;

    public DateOnly MoscowToday
    {
        get
        {
            var moscow = TimeZoneInfo.ConvertTimeFromUtc(UtcNow, MoscowTz);
            return DateOnly.FromDateTime(moscow);
        }
    }
}