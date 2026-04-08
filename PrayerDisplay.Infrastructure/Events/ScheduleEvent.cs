using PrayerDisplay.Domain.Models;

namespace PrayerDisplay.Infrastructure.Events;

public enum ScheduleEventType
{
    Adhan,
    Iqama
}

public sealed class ScheduleEvent
{
    public ScheduleEventType Type { get; }
    public PrayerName Prayer { get; }
    public DateTime OccursAt { get; }

    public ScheduleEvent(
        ScheduleEventType type,
        PrayerName prayer,
        DateTime occursAt)
    {
        Type = type;
        Prayer = prayer;
        OccursAt = occursAt;
    }
}