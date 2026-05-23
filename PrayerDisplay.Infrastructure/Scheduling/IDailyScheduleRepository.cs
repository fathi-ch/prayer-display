namespace PrayerDisplay.Infrastructure.Scheduling;

public interface IDailyScheduleRepository
{
    Task<bool> HasDataAsync(CancellationToken ct = default);
    Task<int> CountAsync(CancellationToken ct = default);
    Task<DateOnly?> GetFirstDateAsync(CancellationToken ct = default);
    Task<DateOnly?> GetLastDateAsync(CancellationToken ct = default);
    Task LoadAsync(IEnumerable<DailyEntry> entries, CancellationToken ct = default);
    Task UpsertDayAsync(DailyEntry entry, CancellationToken ct = default);
    Task<IReadOnlySet<DateOnly>> GetLoadedDatesAsync(CancellationToken ct = default);
    Task<DailyEntry?> GetDayAsync(DateOnly date, CancellationToken ct = default);
    Task ClearAsync(CancellationToken ct = default);
}
