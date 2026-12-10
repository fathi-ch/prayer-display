using PrayerDisplay.Application.Repositories;
using PrayerDisplay.Domain.Models;
using PrayerDisplay.Infrastructure.Scheduling;

namespace PrayerDisplay.Infrastructure.Display;

public sealed class DisplayStateService : IDisplayStateService
{
    private readonly IPrayerScheduleBuilder     _builder;
    private readonly ITimeProvider              _time;
    private readonly IIqamaSettingsRepository   _iqamaSettings;
    private readonly IPrayerOverrideRepository  _overrides;
    private readonly IDisplaySettingsRepository _displaySettings;
    private readonly IRawatibSettingsRepository _rawatibSettings;

    public DisplayStateService(
        IPrayerScheduleBuilder      builder,
        ITimeProvider               time,
        IIqamaSettingsRepository    iqamaSettings,
        IPrayerOverrideRepository   overrides,
        IDisplaySettingsRepository  displaySettings,
        IRawatibSettingsRepository  rawatibSettings)
    {
        _builder         = builder;
        _time            = time;
        _iqamaSettings   = iqamaSettings;
        _overrides       = overrides;
        _displaySettings = displaySettings;
        _rawatibSettings = rawatibSettings;
    }

    public async Task<DisplayState> GetStateAsync(CancellationToken ct = default)
    {
        var now = _time.Now;
        var today = DateOnly.FromDateTime(now);
        var nowTime = TimeOnly.FromDateTime(now);

        var schedule = await _builder.BuildEntryAsync(today, ct);
        var prayers = schedule.Prayers;

        // ===== CURRENT / NEXT =====

        var current = prayers
            .Where(p => p.Adhan <= nowTime)
            .OrderByDescending(p => p.Adhan)
            .FirstOrDefault();

        var next = prayers
            .Where(p => p.Adhan > nowTime)
            .OrderBy(p => p.Adhan)
            .FirstOrDefault();

        DateOnly nextDate = today;
        if (next is null)
        {
            nextDate = today.AddDays(1);
            var tomorrow = await _builder.BuildEntryAsync(nextDate, ct);
            next = tomorrow.Prayers.OrderBy(p => p.Adhan).First();
        }

        // ===== ABSOLUTE TIMES =====

        var referencePrayer = current ?? next;
        var referenceDate   = current is not null ? today : nextDate;

        var currentAdhanTime = referenceDate.ToDateTime(referencePrayer.Adhan);

        var adhanDurationMinutes = await _displaySettings.GetAdhanDurationMinutesAsync(ct);
        var iqamaOffsetMinutes   = await _iqamaSettings.GetOffsetMinutesAsync(referencePrayer.PrayerName, ct);
        var rawatib              = await _rawatibSettings.GetAsync(referencePrayer.PrayerName, ct);
        var currentIqamaTime   = currentAdhanTime.AddMinutes(iqamaOffsetMinutes);

        var nextAdhanTime = nextDate.ToDateTime(next.Adhan);

        // ===== APPLY OVERRIDE (if any) =====
        // A per-day, per-prayer override takes precedence over the schedule + global offset.
        var @override = await _overrides.GetAsync(referenceDate, referencePrayer.PrayerName, ct);
        if (@override is not null)
        {
            if (@override.AdhanOverride.HasValue)
                currentAdhanTime = referenceDate.ToDateTime(@override.AdhanOverride.Value);
            if (@override.IqamaOverride.HasValue)
                currentIqamaTime = referenceDate.ToDateTime(@override.IqamaOverride.Value);
        }

        // ===== PHASE =====

        DisplayPhase phase;

        if (current is null)
        {
            phase = DisplayPhase.NextAdhan;
        }
        else if (now >= currentAdhanTime && now < currentAdhanTime.AddMinutes(adhanDurationMinutes))
        {
            phase = DisplayPhase.AdhanRinging;
        }
        else if (now >= currentAdhanTime.AddMinutes(adhanDurationMinutes) && now < currentIqamaTime)
        {
            phase = DisplayPhase.IqamaCountdown;
        }
        else
        {
            phase = DisplayPhase.NextAdhan;
        }

        return new DisplayState
        {
            Now                  = now,
            CurrentPrayer        = referencePrayer.PrayerName,
            NextPrayer           = next.PrayerName,
            CurrentAdhanTime     = currentAdhanTime,
            CurrentIqamaTime     = currentIqamaTime,
            NextAdhanTime        = nextAdhanTime,
            Phase                = phase,
            AdhanDurationMinutes = adhanDurationMinutes,
            CurrentRawatib       = rawatib,
            Sleep                = await SleepWindowAsync(now, today, prayers, ct),
        };
    }

    // The night that contains `now`, or the coming one: after midnight it started with
    // yesterday's Isha; otherwise it starts with today's Isha and ends before tomorrow's Fajr.
    private async Task<SleepWindow?> SleepWindowAsync(
        DateTime now, DateOnly today, IReadOnlyList<Prayer> todaysPrayers, CancellationToken ct)
    {
        var settings = await _displaySettings.GetSleepSettingsAsync(ct);
        if (!settings.Enabled) return null;

        var fajrToday = todaysPrayers.FirstOrDefault(p => p.PrayerName == PrayerName.Fajr);
        if (fajrToday is null) return null;

        var (ishaDate, fajrDate) = now < today.ToDateTime(fajrToday.Adhan)
            ? (today.AddDays(-1), today)
            : (today, today.AddDays(1));

        var isha = await PrayerTimesAsync(ishaDate, PrayerName.Isha, ct);
        var fajr = await PrayerTimesAsync(fajrDate, PrayerName.Fajr, ct);
        if (isha is null || fajr is null) return null;

        return SleepWindow.For(isha.Value.Iqama, fajr.Value.Adhan, settings.AfterIshaMinutes, settings.BeforeFajrMinutes);
    }

    // Adhan and iqama for one prayer on one date, with the same override rules as the current prayer.
    private async Task<(DateTime Adhan, DateTime Iqama)?> PrayerTimesAsync(DateOnly date, PrayerName name, CancellationToken ct)
    {
        var entry  = await _builder.BuildEntryAsync(date, ct);
        var prayer = entry.Prayers.FirstOrDefault(p => p.PrayerName == name);
        if (prayer is null) return null;

        var adhan = date.ToDateTime(prayer.Adhan);
        var iqama = adhan.AddMinutes(await _iqamaSettings.GetOffsetMinutesAsync(name, ct));

        var @override = await _overrides.GetAsync(date, name, ct);
        if (@override?.AdhanOverride is { } a) adhan = date.ToDateTime(a);
        if (@override?.IqamaOverride is { } i) iqama = date.ToDateTime(i);

        return (adhan, iqama);
    }
}
