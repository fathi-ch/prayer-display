namespace PrayerDisplay.Infrastructure.Scheduling;

public class PrayerScheduleBuilder : IPrayerScheduleBuilder
{
    private readonly ICsvScheduleSource _csv;

    public PrayerScheduleBuilder(ICsvScheduleSource csv)
    {
        _csv = csv;
    }

    public async Task<FinalDailySchedule> BuildAsync(DateOnly date, CancellationToken ct = default)
    {
        var schedule = await _csv.GetByDateAsync(date, ct);

        if (schedule is null)
            throw new InvalidOperationException("No schedule found for the given date");

        return schedule;
    }

    public Task<DailyEntry> BuildEntryAsync(DateOnly date, CancellationToken ct = default)
    {
        var schedule = _csv.GetPrayersByDate(date, ct);
        
        if (schedule is null)
            throw new InvalidOperationException("No schedule found for the given date");

        return Task.FromResult(schedule);
        
    }
    
}