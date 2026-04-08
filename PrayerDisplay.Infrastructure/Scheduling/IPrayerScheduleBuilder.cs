namespace PrayerDisplay.Infrastructure.Scheduling;

public interface IPrayerScheduleBuilder
{
    Task<FinalDailySchedule> BuildAsync(DateOnly date, CancellationToken ct = default);
    Task<DailyEntry> BuildEntryAsync(DateOnly date, CancellationToken ct = default);
}