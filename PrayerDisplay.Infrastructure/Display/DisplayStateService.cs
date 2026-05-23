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
        };
    }
}
