namespace PrayerDisplay.Infrastructure.Scheduling;

public interface ICsvScheduleSource
{
    Task<DailyEntry> GetPrayersByDateAsync(DateOnly date, CancellationToken ct = default);
}