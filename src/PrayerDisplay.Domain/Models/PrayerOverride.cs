namespace PrayerDisplay.Domain.Models;

/// <summary>
/// A per-prayer, per-day override for adhan and/or iqama times.
/// Takes precedence over the schedule + global IqamaSettings for the named prayer on the named date.
/// Maps 1:1 to a future PrayerOverrides DB table.
/// </summary>
public record PrayerOverride(
    DateOnly Date,
    PrayerName Prayer,
    TimeOnly? AdhanOverride,
    TimeOnly? IqamaOverride
);
