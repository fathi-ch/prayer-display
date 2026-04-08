using PrayerDisplay.Domain.Data;
using PrayerDisplay.Domain.Models;

namespace PrayerDisplay.Infrastructure.Scheduling;

public class FinalDailySchedule
{
    public DateOnly Date { get; }

    public IReadOnlyList<PrayerSchedule> Prayers { get; }

    public IReadOnlyList<SpecialTimeEntry> SpecialTimes { get; }

    public FinalDailySchedule(DateOnly date, IEnumerable<PrayerSchedule> prayers, IEnumerable<SpecialTimeEntry> specialTimes)
    {
        var prayerList = prayers?.ToList() ?? throw new ArgumentNullException(nameof(prayers));

        if (prayerList.Count != 5)
            throw new ArgumentException("Exactly 5 prayers required");

        if (prayerList.Select(p => p.Prayer).Distinct<PrayerName>().Count() != 5)
            throw new ArgumentException("Duplicate prayers detected");

        Date = date;
        Prayers = prayerList.AsReadOnly();

        SpecialTimes = (specialTimes ?? Enumerable.Empty<SpecialTimeEntry>())
            .ToList()
            .AsReadOnly();
    }
}