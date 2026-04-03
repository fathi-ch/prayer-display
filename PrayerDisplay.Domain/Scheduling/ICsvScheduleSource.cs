namespace PrayerDisplay.Domain.Scheduling;

public interface ICsvScheduleSource
{
    Task<FinalDailySchedule?> GetByDateAsync(DateOnly date, CancellationToken ct = default);
}