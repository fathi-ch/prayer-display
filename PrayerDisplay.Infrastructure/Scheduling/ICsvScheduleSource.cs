namespace PrayerDisplay.Infrastructure.Scheduling;

public interface ICsvScheduleSource
{
    Task<FinalDailySchedule?> GetByDateAsync(DateOnly date, CancellationToken ct = default);
    DailyEntry GetPrayersByDate(DateOnly date, CancellationToken ct = default);
}