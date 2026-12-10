using PrayerDisplay.Domain.Data;
using PrayerDisplay.Domain.Models;

namespace PrayerDisplay.Infrastructure.Scheduling;

public record DailyEntry(DateOnly Date, IReadOnlyList<Prayer> Prayers , IReadOnlyList<SpecialTimeEntry> Specials)
{
}