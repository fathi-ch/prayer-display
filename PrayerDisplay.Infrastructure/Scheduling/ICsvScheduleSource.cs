namespace PrayerDisplay.Infrastructure.Scheduling;

public interface ICsvScheduleSource
{
    DailyEntry GetPrayersByDate(DateOnly date, CancellationToken ct = default);
}