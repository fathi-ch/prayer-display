using PrayerDisplay.Domain.Models;

namespace PrayerDisplay.Domain.Data;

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