using PrayerDisplay.Domain.Data;
using PrayerDisplay.Domain.Models;

namespace PrayerDisplay.Infrastructure.Scheduling;

public class DummyCsvScheduleSource : ICsvScheduleSource
{
    public Task<FinalDailySchedule?> GetByDateAsync(DateOnly date, CancellationToken ct = default)
    {
        var prayers = new[]
        {
            new PrayerSchedule(PrayerName.Fajr,    new TimeOnly(5, 00), new TimeOnly(5, 20)),
            new PrayerSchedule(PrayerName.Dhuhr,   new TimeOnly(13, 00), new TimeOnly(13, 20)),
            new PrayerSchedule(PrayerName.Asr,     new TimeOnly(17, 00), new TimeOnly(17, 20)),
            new PrayerSchedule(PrayerName.Maghrib, new TimeOnly(19, 30), new TimeOnly(19, 35)),
            new PrayerSchedule(PrayerName.Isha,    new TimeOnly(21, 00), new TimeOnly(21, 20)),
        };

        var specials = new[]
        {
            new SpecialTimeEntry(SpecialTime.Imsak, new TimeOnly(4, 50)),
            new SpecialTimeEntry(SpecialTime.Sunrise, new TimeOnly(6, 30))
        };

        var schedule = new FinalDailySchedule(date, prayers, specials);

        return Task.FromResult<FinalDailySchedule?>(schedule);
    }

    public DailyEntry GetPrayersByDate(DateOnly date, CancellationToken ct = default)
    {
        var prayers = new[]
        {
            new Prayer(PrayerName.Fajr,    new TimeOnly(5, 00), new TimeOnly(5, 20)),
            new Prayer(PrayerName.Dhuhr,   new TimeOnly(13, 00), new TimeOnly(13, 20)),
            new Prayer(PrayerName.Asr,     new TimeOnly(16, 00), new TimeOnly(16, 20)),
            new Prayer(PrayerName.Maghrib, new TimeOnly(19, 30), new TimeOnly(19, 35)),
            new Prayer(PrayerName.Isha,    new TimeOnly(21, 00), new TimeOnly(21, 20)),
        };

        var specials = new[]
        {
            new SpecialTimeEntry(SpecialTime.Imsak, new TimeOnly(4, 50)),
            new SpecialTimeEntry(SpecialTime.Sunrise, new TimeOnly(6, 30))
        };
        
        return prayers.Length != 5 ? throw new ArgumentException("Exactly 5 prayers required") :
            // if (prayers.Select(p => p.Name).Distinct<PrayerName>().Count() != 5)
            //     throw new ArgumentException("Duplicate prayers detected");
            new DailyEntry(prayers.AsReadOnly(), specials.AsReadOnly());
    }
}