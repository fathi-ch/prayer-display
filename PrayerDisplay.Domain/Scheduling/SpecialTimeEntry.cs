namespace PrayerDisplay.Domain.Scheduling;

public class SpecialTimeEntry
{
    public SpecialTime Type { get; }
    public TimeOnly Time { get; }

    public SpecialTimeEntry(SpecialTime type, TimeOnly time)
    {
        Type = type;
        Time = time;
    }
}