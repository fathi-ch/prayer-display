namespace PrayerDisplay.Infrastructure.Scheduling;

public interface IDailyScheduleRepository
{
    Task<IReadOnlyList<DailyEntry>> GetAllAsync(CancellationToken ct = default);   // ordered by date
    Task LoadAsync(IEnumerable<DailyEntry> entries, CancellationToken ct = default);
    Task UpsertDayAsync(DailyEntry entry, CancellationToken ct = default);
    Task DeleteDayAsync(DateOnly date, CancellationToken ct = default);
    Task ClearAsync(CancellationToken ct = default);
}
