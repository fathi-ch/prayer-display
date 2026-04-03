namespace PrayerDisplay.Domain.Scheduling;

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
}