namespace PrayerDisplay.Domain.Events;

public enum ScheduleEventType
{
    Adhan,
    Iqama
}

public sealed class ScheduleEvent
{
    public ScheduleEventType Type { get; }
    public Scheduling.PrayerName Prayer { get; }
    public DateTime OccursAt { get; }

    public ScheduleEvent(
        ScheduleEventType type,
        Scheduling.PrayerName prayer,
        DateTime occursAt)
    {
        Type = type;
        Prayer = prayer;
        OccursAt = occursAt;
    }
}