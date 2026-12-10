namespace PrayerDisplay.Domain.Models;

public record Reminder(
    int              Id,
    ReminderCategory Category,
    string           TextAr,
    string           TextEn,
    int              SortOrder,
    bool             IsEnabled,
    string?          Icon   = null,
    ReminderKind     Kind   = ReminderKind.Notice,
    string?          Source = null,
    ReminderDays     Days   = ReminderDays.Every
);
