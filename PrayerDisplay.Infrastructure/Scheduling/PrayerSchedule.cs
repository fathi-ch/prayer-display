using PrayerDisplay.Domain.Models;

namespace PrayerDisplay.Infrastructure.Scheduling;

public class PrayerSchedule
{
    public PrayerName Prayer { get; }
    public TimeOnly Adhan { get; }
    public TimeOnly Iqama { get; }

    public PrayerSchedule(PrayerName prayer, TimeOnly adhan, TimeOnly iqama)
    {
        if (iqama <= adhan)
            throw new ArgumentException("Iqama must be after Adhan");

        Prayer = prayer;
        Adhan = adhan;
        Iqama = iqama;
    }
}