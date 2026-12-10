namespace PrayerDisplay.Domain.Models;

// Days a reminder is shown on. Every = no restriction; otherwise any matching flag shows it.
[Flags]
public enum ReminderDays
{
    Every               = 0,
    Friday              = 1,
    EveOfMondayThursday = 2, // Sunday and Wednesday — the night before the Sunnah fasts
    WhiteDays           = 4, // Hijri 12–14 — the eve and days of fasting the 13th–15th
    Ramadan             = 8, // Hijri month 9
}
