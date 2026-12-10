using System.Globalization;

namespace PrayerDisplay.Domain.Models;

public static class ReminderRules
{
    private static readonly HijriCalendar Hijri = new();

    // Reading pace for a screen seen from across the hall: a fixed lead-in plus time per word
    // of the longer language (both are shown), kept between a floor and a ceiling.
    private const double LeadInSeconds  = 4;
    private const double SecondsPerWord = 0.4;
    private const double MinSeconds     = 8;
    private const double MaxSeconds     = 30;

    public static bool IsActiveOn(Reminder reminder, DateTime date, int hijriOffset = 0)
    {
        var days = reminder.Days;
        if (days == ReminderDays.Every) return true;

        var hijriDate  = date.AddDays(hijriOffset);
        var hijriDay   = Hijri.GetDayOfMonth(hijriDate);
        var hijriMonth = Hijri.GetMonth(hijriDate);

        return (days.HasFlag(ReminderDays.Friday)              && date.DayOfWeek == DayOfWeek.Friday)
            || (days.HasFlag(ReminderDays.EveOfMondayThursday) && date.DayOfWeek is DayOfWeek.Sunday or DayOfWeek.Wednesday)
            || (days.HasFlag(ReminderDays.WhiteDays)           && hijriDay is >= 12 and <= 14)
            || (days.HasFlag(ReminderDays.Ramadan)             && hijriMonth == 9);
    }

    public static TimeSpan DisplayDuration(Reminder reminder)
    {
        var words   = Math.Max(WordCount(reminder.TextAr), WordCount(reminder.TextEn));
        var seconds = Math.Clamp(LeadInSeconds + SecondsPerWord * words, MinSeconds, MaxSeconds);
        return TimeSpan.FromSeconds(seconds);
    }

    public static IReadOnlyList<Reminder> Select(
        IEnumerable<Reminder> all, ReminderCategory category, DateTime date, int hijriOffset) =>
        all.Where(r => r.IsEnabled && r.Category == category && IsActiveOn(r, date, hijriOffset))
           .OrderBy(r => r.SortOrder).ThenBy(r => r.Id)
           .ToList();

    private static int WordCount(string? text) =>
        string.IsNullOrWhiteSpace(text)
            ? 0
            : text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
}
