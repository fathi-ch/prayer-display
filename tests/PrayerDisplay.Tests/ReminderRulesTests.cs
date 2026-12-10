using System.Globalization;
using PrayerDisplay.Domain.Models;

namespace PrayerDisplay.Tests;

public class ReminderRulesTests
{
    private static readonly HijriCalendar Hijri = new();

    private static Reminder R(
        ReminderDays     days     = ReminderDays.Every,
        string           ar       = "نص",
        string           en       = "text",
        ReminderCategory category = ReminderCategory.BeforeAdhan,
        bool             enabled  = true,
        int              sort     = 1,
        int              id       = 1) =>
        new(id, category, ar, en, sort, enabled, Days: days);

    private static DateTime HijriDate(int month, int day) => new(1448, month, day, Hijri);

    // ── IsActiveOn ────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("2026-10-23")] // Friday
    [InlineData("2026-10-26")] // Monday
    public void Every_is_active_on_any_day(string date) =>
        Assert.True(ReminderRules.IsActiveOn(R(), DateTime.Parse(date, CultureInfo.InvariantCulture)));

    [Theory]
    [InlineData("2026-10-23", true)]  // Friday
    [InlineData("2026-10-24", false)] // Saturday
    public void Friday_only_on_fridays(string date, bool expected) =>
        Assert.Equal(expected, ReminderRules.IsActiveOn(R(ReminderDays.Friday), DateTime.Parse(date, CultureInfo.InvariantCulture)));

    [Theory]
    [InlineData("2026-10-25", true)]  // Sunday — eve of Monday
    [InlineData("2026-10-28", true)]  // Wednesday — eve of Thursday
    [InlineData("2026-10-26", false)] // Monday itself
    public void Eve_of_monday_thursday_on_sunday_and_wednesday(string date, bool expected) =>
        Assert.Equal(expected, ReminderRules.IsActiveOn(R(ReminderDays.EveOfMondayThursday), DateTime.Parse(date, CultureInfo.InvariantCulture)));

    [Theory]
    [InlineData(11, false)]
    [InlineData(12, true)] // eve of the 13th
    [InlineData(13, true)]
    [InlineData(14, true)] // eve of the 15th
    [InlineData(15, false)]
    public void White_days_on_hijri_12_to_14(int hijriDay, bool expected) =>
        Assert.Equal(expected, ReminderRules.IsActiveOn(R(ReminderDays.WhiteDays), HijriDate(5, hijriDay)));

    [Fact]
    public void Hijri_offset_shifts_the_hijri_day()
    {
        var day11 = HijriDate(5, 11);
        Assert.False(ReminderRules.IsActiveOn(R(ReminderDays.WhiteDays), day11, hijriOffset: 0));
        Assert.True(ReminderRules.IsActiveOn(R(ReminderDays.WhiteDays), day11, hijriOffset: 1));
    }

    [Fact]
    public void Ramadan_only_in_hijri_month_9()
    {
        Assert.True(ReminderRules.IsActiveOn(R(ReminderDays.Ramadan), HijriDate(9, 10)));
        Assert.False(ReminderRules.IsActiveOn(R(ReminderDays.Ramadan), HijriDate(8, 10)));
    }

    [Fact]
    public void Combined_flags_match_if_any_flag_matches()
    {
        var friday = DateTime.Parse("2026-10-23", CultureInfo.InvariantCulture); // not Ramadan
        Assert.True(ReminderRules.IsActiveOn(R(ReminderDays.Friday | ReminderDays.Ramadan), friday));
    }

    // ── DisplayDuration ───────────────────────────────────────────────────────

    [Fact]
    public void Short_text_gets_the_minimum() =>
        Assert.Equal(TimeSpan.FromSeconds(8), ReminderRules.DisplayDuration(R(ar: "أصمت هاتفك", en: "Silence your phone")));

    [Fact]
    public void Duration_follows_the_longer_language()
    {
        var en = string.Join(' ', Enumerable.Repeat("word", 40)); // 4 + 0.4 × 40 = 20 s
        Assert.Equal(TimeSpan.FromSeconds(20), ReminderRules.DisplayDuration(R(ar: "قصير", en: en)));
    }

    [Fact]
    public void Very_long_text_is_capped()
    {
        var ar = string.Join(' ', Enumerable.Repeat("كلمة", 200));
        Assert.Equal(TimeSpan.FromSeconds(30), ReminderRules.DisplayDuration(R(ar: ar, en: "")));
    }

    // ── Select ────────────────────────────────────────────────────────────────

    [Fact]
    public void Select_filters_by_category_enabled_and_day_then_orders()
    {
        var saturday = DateTime.Parse("2026-10-24", CultureInfo.InvariantCulture);
        var all = new[]
        {
            R(id: 1, sort: 2),
            R(id: 2, sort: 1),
            R(id: 3, enabled: false),
            R(id: 4, category: ReminderCategory.AfterPrayer),
            R(id: 5, days: ReminderDays.Friday),
            R(id: 6, sort: 1),
        };

        var ids = ReminderRules.Select(all, ReminderCategory.BeforeAdhan, saturday, hijriOffset: 0).Select(r => r.Id);

        Assert.Equal([2, 6, 1], ids);
    }
}
