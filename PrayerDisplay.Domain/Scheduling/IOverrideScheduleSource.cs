namespace PrayerDisplay.Domain.Scheduling;

public interface IOverrideScheduleSource
{
    Task<FinalDailySchedule?> GetByDateAsync(DateOnly date, CancellationToken ct = default);
}