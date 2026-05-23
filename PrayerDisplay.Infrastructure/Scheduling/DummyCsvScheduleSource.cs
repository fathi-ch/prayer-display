using PrayerDisplay.Domain.Data;
using PrayerDisplay.Domain.Models;

namespace PrayerDisplay.Infrastructure.Scheduling;

public class DummyCsvScheduleSource : ICsvScheduleSource
{
    public Task<DailyEntry> GetPrayersByDateAsync(DateOnly date, CancellationToken ct = default)
    {
        var dhuhrTime = date.DayOfWeek == DayOfWeek.Friday
            ? new TimeOnly(13, 00)
            : new TimeOnly(13, 50);

        var prayers = new[]
        {
            new Prayer(PrayerName.Fajr,    new TimeOnly(5,  00)),
            new Prayer(PrayerName.Dhuhr,   dhuhrTime),
            new Prayer(PrayerName.Asr,     new TimeOnly(15, 00)),
            new Prayer(PrayerName.Maghrib, new TimeOnly(19, 04)),
            new Prayer(PrayerName.Isha,    new TimeOnly(21, 00)),
        };

        var specials = new[]
        {
            new SpecialTimeEntry(SpecialTime.Imsak,   new TimeOnly(4, 50)),
            new SpecialTimeEntry(SpecialTime.Sunrise,  new TimeOnly(6, 30)),
        };

        return Task.FromResult(new DailyEntry(date, prayers.AsReadOnly(), specials.AsReadOnly()));
    }
}
