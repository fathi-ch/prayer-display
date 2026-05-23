namespace PrayerDisplay.Infrastructure.Scheduling;

public class PrayerScheduleBuilder : IPrayerScheduleBuilder
{
    private readonly ICsvScheduleSource _source;

    public PrayerScheduleBuilder(ICsvScheduleSource source) => _source = source;

    public Task<DailyEntry> BuildEntryAsync(DateOnly date, CancellationToken ct = default) =>
        _source.GetPrayersByDateAsync(date, ct);
    
}