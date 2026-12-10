namespace PrayerDisplay.Infrastructure.Scheduling;

public interface IPrayerScheduleBuilder
{
    Task<DailyEntry> BuildEntryAsync(DateOnly date, CancellationToken ct = default);
}