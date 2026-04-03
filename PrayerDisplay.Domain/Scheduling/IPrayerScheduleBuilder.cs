namespace PrayerDisplay.Domain.Scheduling;

public interface IPrayerScheduleBuilder
{
    Task<FinalDailySchedule> BuildAsync(DateOnly date, CancellationToken ct = default);
}