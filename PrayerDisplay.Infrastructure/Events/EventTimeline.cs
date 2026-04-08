namespace PrayerDisplay.Infrastructure.Events;

public class EventTimeline
{
    private readonly IReadOnlyList<ScheduleEvent> _events;

    public EventTimeline(IReadOnlyList<ScheduleEvent> events)
    {
        _events = events;
    }

    public ScheduleEvent? GetNext(DateTime now)
    {
        return _events.FirstOrDefault(e => e.OccursAt > now);
    }

    public TimeSpan? GetCountdown(DateTime now)
    {
        var next = GetNext(now);
        if (next is null) return null;

        return next.OccursAt - now;
    }
    
    public ScheduleEvent? GetNextForDisplay(DateTime now)
    {
        // 1. Try next IQAMA
        var iqama = _events
            .Where(e => e.Type == ScheduleEventType.Iqama && e.OccursAt > now)
            .OrderBy(e => e.OccursAt)
            .FirstOrDefault();

        if (iqama is not null)
            return iqama;

        // 2. Fallback to next Adhan
        return _events
            .Where(e => e.Type == ScheduleEventType.Adhan && e.OccursAt > now)
            .OrderBy(e => e.OccursAt)
            .FirstOrDefault();
    }
    
}