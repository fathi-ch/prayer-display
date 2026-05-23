using PrayerDisplay.Domain.Models;

namespace PrayerDisplay.Domain.Data;

public record SpecialTimeEntry(SpecialTime Type, TimeOnly Time);
