using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using PrayerDisplay.Application.Repositories;
using PrayerDisplay.Domain.Data;
using PrayerDisplay.Domain.Models;
using PrayerDisplay.Infrastructure.Scheduling;

namespace PrayerDisplay.Web.Components.Pages;

public partial class Admin
{
    [Inject] private IDailyScheduleRepository   Schedule        { get; set; } = default!;
    [Inject] private IIqamaSettingsRepository   IqamaRepo       { get; set; } = default!;
    [Inject] private IReminderRepository        ReminderRepo    { get; set; } = default!;
    [Inject] private IDisplaySettingsRepository DisplaySettings { get; set; } = default!;
    [Inject] private IRawatibSettingsRepository RawatibRepo     { get; set; } = default!;
    [Inject] private IJSRuntime                 JS              { get; set; } = default!;
    [Inject] private PrayerDisplay.Infrastructure.Display.IDisplayStateService DisplayState { get; set; } = default!;
    [Inject] private IWebHostEnvironment        Env             { get; set; } = default!;

    // ── Access (see AdminPassword) — locks again when the page is left ───────
    private bool   _unlocked;
    private bool   _passwordError;
    private bool   _checkingPassword;
    private string _password = string.Empty;

    // ── Language ──────────────────────────────────────────────────────────────
    private bool   _isArabic  = true;
    private string _activeTab = "schedule";

    // ── Schedule tab ──────────────────────────────────────────────────────────
    private string          _csvText          = string.Empty;
    private string?         _selectedFileName;
    private CsvParseResult? _parseResult;
    private string?         _importedMessage;

    private IReadOnlyList<DailyEntry> _days = [];   // ordered by date
    private bool      _hasData       => _days.Count > 0;
    private int       _scheduleCount => _days.Count;
    private DateOnly? _firstDate     => _hasData ? _days[0].Date  : null;
    private DateOnly? _lastDate      => _hasData ? _days[^1].Date : null;

    // ── Settings tab ──────────────────────────────────────────────────────────
    private int                         _hijriOffset          = 0;
    private int                         _adhanDuration        = 5;
    private IReadOnlyList<IqamaSetting> _iqamaSettings        = [];
    private string?                     _settingsSavedMessage;

    // ── Rawatib tab ───────────────────────────────────────────────────────────
    private IReadOnlyList<RawatibSetting> _rawatibSettings = [];

    // ── Screen picker ─────────────────────────────────────────────────────────
    private List<ScreenInfo>? _screens;
    private bool              _screensDetected;
    private int               _preferredScreen = 0;

    // ── Schedule list: always-visible new-day row, edit in place, delete ─────
    private enum ListPeriod { Day, Week, Month }
    private ListPeriod _period    = ListPeriod.Week;
    private bool       _showImport;          // CSV import panel inside the list card
    private DateOnly  _periodStart = WeekStart(DateOnly.FromDateTime(DateTime.Today));
    private DayDraft  _newDay = new();      // top row, pre-filled so the admin only adjusts it
    private DayDraft? _editDay;             // existing row open for editing
    private DateOnly? _confirmDeleteDate;   // row asking "Delete?"
    private string?   _dayError;
    private string?   _manualSavedMessage;

    // ── Reminders tab ─────────────────────────────────────────────────────────
    private IReadOnlyList<Reminder> _allReminders    = [];
    private ReminderCategory?       _addingCategory;
    private string                  _newReminderAr   = string.Empty;
    private string                  _newReminderEn   = string.Empty;
    private string?                 _newReminderIcon;
    private ReminderKind            _newReminderKind   = ReminderKind.Notice;
    private string                  _newReminderSource = string.Empty;
    private ReminderDays            _newReminderDays   = ReminderDays.Every;
    private int                     _editingReminderId;   // 0 = adding a new one
    private const int               MaxPerCategory   = 15;
    private const int               SoftCharLimit    = 90; // fits the side card at full size

    private static readonly ReminderDays[] SelectableDays =
        [ReminderDays.Friday, ReminderDays.EveOfMondayThursday, ReminderDays.WhiteDays, ReminderDays.Ramadan];

    private static readonly (string Name, string Label)[] AvailableIcons =
    [
        ("volume-x",   "🔇 Silence"),
        ("moon",       "🌙 Moon"),
        ("book-open",  "📖 Book"),
        ("hands-pray", "🤲 Hands (pray)"),
        ("heart",      "❤ Heart"),
        ("star",       "⭐ Star"),
    ];

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;

        await JS.InvokeVoidAsync("initAutoFullscreen");

        var lang         = await JS.InvokeAsync<string>("getLang");
        var storedOffset = await JS.InvokeAsync<int>("getHijriOffset");
        _isArabic        = lang == "ar";
        _hijriOffset     = Math.Clamp(storedOffset, -2, 2);
        _adhanDuration   = await DisplaySettings.GetAdhanDurationMinutesAsync();
        _sleep           = await DisplaySettings.GetSleepSettingsAsync();
        _sleepWindow     = (await DisplayState.GetStateAsync()).Sleep;
        _iqamaSettings   = await IqamaRepo.GetAllAsync();
        _rawatibSettings = await RawatibRepo.GetAllAsync();
        _preferredScreen = await JS.InvokeAsync<int>("getPreferredScreen");
        await RefreshScheduleStatusAsync();
        await LoadRemindersAsync();
        StateHasChanged();
    }

    private async Task UnlockAsync()
    {
        _checkingPassword = true;
        if (AdminPassword.Matches(_password))
        {
            _unlocked      = true;
            _passwordError = false;
        }
        else
        {
            await Task.Delay(1000); // slow down guessing
            _passwordError = true;
        }
        _password         = string.Empty;
        _checkingPassword = false;
    }

    // ── Schedule ──────────────────────────────────────────────────────────────

    private async Task RefreshScheduleStatusAsync()
    {
        _days   = await Schedule.GetAllAsync();
        _newDay = NextNewDay();
    }

    private void Validate()
    {
        _importedMessage = null;
        _parseResult = CsvScheduleParser.Parse(_csvText);
    }

    private async Task Import()
    {
        if (_parseResult?.IsValid != true) return;
        await Schedule.LoadAsync(_parseResult.Entries);
        await RefreshScheduleStatusAsync();
        _importedMessage = _isArabic
            ? $"تم استيراد {_scheduleCount} يوم ({_firstDate:yyyy-MM-dd} → {_lastDate:yyyy-MM-dd})."
            : $"Imported {_scheduleCount} days ({_firstDate:yyyy-MM-dd} → {_lastDate:yyyy-MM-dd}).";
        _parseResult = null;
        _csvText     = string.Empty;
        _showImport  = false;
    }

    private async Task ClearStore()
    {
        await Schedule.ClearAsync();
        await RefreshScheduleStatusAsync();
        _importedMessage = _isArabic
            ? "تم مسح الجدول. يُستخدم الجدول الافتراضي."
            : "Schedule cleared. Using built-in dummy data.";
        _parseResult = null;
    }

    private async Task OnFileSelected(InputFileChangeEventArgs e)
    {
        _selectedFileName = e.File.Name;
        using var reader  = new System.IO.StreamReader(e.File.OpenReadStream(maxAllowedSize: 512 * 1024));
        _csvText          = await reader.ReadToEndAsync();
        Validate();
    }

    // ── Settings: Adhan duration ──────────────────────────────────────────────

    private async Task AdjustAdhanDurationAsync(int delta)
    {
        _settingsSavedMessage = null;
        var next = Math.Clamp(_adhanDuration + delta, 1, 15);
        if (next == _adhanDuration) return;
        await DisplaySettings.SetAdhanDurationMinutesAsync(next);
        _adhanDuration = next;
        _settingsSavedMessage = _isArabic
            ? $"تم الحفظ — مدة الأذان: {next} دقائق"
            : $"Saved — Adhan duration: {next} min";
    }

    // ── Settings: night sleep ─────────────────────────────────────────────────

    private SleepSettings                        _sleep = SleepSettings.Default;
    private PrayerDisplay.Domain.Models.SleepWindow? _sleepWindow;

    private Task ToggleSleepAsync() => SaveSleepAsync(_sleep with { Enabled = !_sleep.Enabled });

    private Task AdjustSleepAsync(int afterIshaDelta, int beforeFajrDelta) => SaveSleepAsync(_sleep with
    {
        AfterIshaMinutes  = _sleep.AfterIshaMinutes  + afterIshaDelta,
        BeforeFajrMinutes = _sleep.BeforeFajrMinutes + beforeFajrDelta,
    });

    private async Task SaveSleepAsync(SleepSettings next)
    {
        _settingsSavedMessage = null;
        next = next.Clamped();
        if (next == _sleep) return;
        await DisplaySettings.SetSleepSettingsAsync(next);
        _sleep       = next;
        _sleepWindow = (await DisplayState.GetStateAsync()).Sleep;
        _settingsSavedMessage = _isArabic ? "تم حفظ إعدادات وضع النوم" : "Saved — night sleep";
    }

    // ── Settings: Hijri ───────────────────────────────────────────────────────

    private async Task AdjustHijri(int delta)
    {
        _hijriOffset = Math.Clamp(_hijriOffset + delta, -2, 2);
        await JS.InvokeVoidAsync("setHijriOffset", _hijriOffset);
    }

    // ── Settings: Iqama ───────────────────────────────────────────────────────

    private async Task AdjustIqamaAsync(PrayerName prayer, int delta)
    {
        _settingsSavedMessage = null;
        var current = _iqamaSettings.First(s => s.Prayer == prayer).OffsetMinutes;
        var next    = Math.Clamp(current + delta, 1, 60);
        if (next == current) return;

        await IqamaRepo.SetOffsetMinutesAsync(prayer, next);
        _iqamaSettings = await IqamaRepo.GetAllAsync();

        _settingsSavedMessage = _isArabic
            ? $"تم الحفظ — {GetPrayerLabel(prayer)}: {next} دقيقة"
            : $"Saved — {GetPrayerLabel(prayer)}: {next} min";
    }

    // ── Rawatib CRUD ──────────────────────────────────────────────────────────

    private async Task AdjustRawatibAsync(PrayerName prayer, bool isBefore, int delta)
    {
        _settingsSavedMessage = null;
        var current = _rawatibSettings.FirstOrDefault(r => r.Prayer == prayer);
        if (current is null) return;

        var currentVal = isBefore ? current.BeforeRakat : current.AfterRakat;
        var next       = Math.Clamp(currentVal + delta * 2, 0, 4);
        if (next == currentVal) return;

        var newBefore = isBefore ? next : current.BeforeRakat;
        var newAfter  = isBefore ? current.AfterRakat : next;
        await RawatibRepo.SetAsync(prayer, newBefore, newAfter);
        _rawatibSettings = await RawatibRepo.GetAllAsync();

        _settingsSavedMessage = _isArabic
            ? $"تم الحفظ — {GetPrayerLabel(prayer)}"
            : $"Saved — {GetPrayerLabel(prayer)}";
    }

    private string FormatRakat(int rakat) => rakat switch
    {
        0 => _isArabic ? "—" : "—",
        2 => _isArabic ? "ركعتان" : "2 rak.",
        4 => _isArabic ? "٤ ركعات" : "4 rak.",
        _ => rakat.ToString(),
    };

    // ── Reminders CRUD ────────────────────────────────────────────────────────

    private IEnumerable<Reminder> RemindersFor(ReminderCategory cat) =>
        _allReminders.Where(r => r.Category == cat);

    private async Task LoadRemindersAsync() =>
        _allReminders = await ReminderRepo.GetAllAsync();

    private async Task ToggleReminderAsync(Reminder r)
    {
        await ReminderRepo.UpsertAsync(r with { IsEnabled = !r.IsEnabled });
        await LoadRemindersAsync();
    }

    private async Task DeleteReminderAsync(int id)
    {
        await ReminderRepo.DeleteAsync(id);
        await LoadRemindersAsync();
    }

    private void BeginAdd(ReminderCategory cat)
    {
        ResetReminderForm();
        _addingCategory = cat;
    }

    private void BeginEdit(Reminder r)
    {
        _addingCategory    = r.Category;
        _editingReminderId = r.Id;
        _newReminderAr     = r.TextAr;
        _newReminderEn     = r.TextEn;
        _newReminderIcon   = r.Icon;
        _newReminderKind   = r.Kind;
        _newReminderSource = r.Source ?? string.Empty;
        _newReminderDays   = r.Days;
    }

    private void CancelAdd() => ResetReminderForm();

    private void ResetReminderForm()
    {
        _addingCategory    = null;
        _editingReminderId = 0;
        _newReminderAr     = string.Empty;
        _newReminderEn     = string.Empty;
        _newReminderIcon   = null;
        _newReminderKind   = ReminderKind.Notice;
        _newReminderSource = string.Empty;
        _newReminderDays   = ReminderDays.Every;
    }

    // What the form would save — rendered live by the preview.
    private Reminder DraftReminder => new(
        _editingReminderId, _addingCategory ?? ReminderCategory.BeforeAdhan,
        _newReminderAr.Trim(), _newReminderEn.Trim(), 0, true,
        _newReminderKind == ReminderKind.Notice && !string.IsNullOrEmpty(_newReminderIcon) ? _newReminderIcon : null,
        _newReminderKind,
        string.IsNullOrWhiteSpace(_newReminderSource) ? null : _newReminderSource.Trim(),
        _newReminderDays);

    private int DraftSeconds => (int)Math.Round(ReminderRules.DisplayDuration(DraftReminder).TotalSeconds);

    private async Task SaveReminderAsync()
    {
        if (_addingCategory is null) return;
        if (string.IsNullOrWhiteSpace(_newReminderAr) && string.IsNullOrWhiteSpace(_newReminderEn)) return;

        var draft = DraftReminder;
        var cat   = draft.Category;

        if (_editingReminderId == 0)
        {
            if (_allReminders.Count(r => r.Category == cat) >= MaxPerCategory) return;

            var nextSort = _allReminders.Where(r => r.Category == cat)
                                        .Select(r => r.SortOrder)
                                        .DefaultIfEmpty(0)
                                        .Max() + 1;
            await ReminderRepo.UpsertAsync(draft with { SortOrder = nextSort });
        }
        else if (_allReminders.FirstOrDefault(r => r.Id == _editingReminderId) is { } existing)
        {
            // Order and on/off state are not part of the form.
            await ReminderRepo.UpsertAsync(draft with { SortOrder = existing.SortOrder, IsEnabled = existing.IsEnabled });
        }

        await LoadRemindersAsync();
        ResetReminderForm();
    }

    private string GetKindLabel(ReminderKind kind) => (kind, _isArabic) switch
    {
        (ReminderKind.Ayah,   true)  => "آية",
        (ReminderKind.Hadith, true)  => "حديث",
        (ReminderKind.Dhikr,  true)  => "ذكر",
        (_,                   true)  => "تنبيه",
        (ReminderKind.Ayah,   false) => "Quran verse",
        (ReminderKind.Hadith, false) => "Hadith",
        (ReminderKind.Dhikr,  false) => "Dhikr",
        _                            => "Notice",
    };

    private string GetDaysLabel(ReminderDays days) => string.Join(_isArabic ? "، " : ", ",
        SelectableDays.Where(d => days.HasFlag(d)).Select(d => (d, _isArabic) switch
        {
            (ReminderDays.Friday,              true)  => "الجمعة",
            (ReminderDays.EveOfMondayThursday, true)  => "الأحد والأربعاء (قبل صيام الاثنين والخميس)",
            (ReminderDays.WhiteDays,           true)  => "الأيام البيض (١٢–١٤ هجري)",
            (ReminderDays.Ramadan,             true)  => "رمضان",
            (ReminderDays.Friday,              false) => "Fridays",
            (ReminderDays.EveOfMondayThursday, false) => "Sun & Wed (eve of Mon/Thu fast)",
            (ReminderDays.WhiteDays,           false) => "White days (Hijri 12–14)",
            _                                         => "Ramadan",
        }));

    private string GetCategoryLabel(ReminderCategory cat) => _isArabic
        ? cat switch
        {
            ReminderCategory.BeforeAdhan  => "قبل الأذان",
            ReminderCategory.AdhanToIqama => "بين الأذان والإقامة",
            ReminderCategory.AfterPrayer  => "أذكار ما بعد الصلاة",
            _                             => cat.ToString()
        }
        : cat switch
        {
            ReminderCategory.BeforeAdhan  => "Before Adhan",
            ReminderCategory.AdhanToIqama => "Between Adhan & Iqama",
            ReminderCategory.AfterPrayer  => "After Prayer (Athkar)",
            _                             => cat.ToString()
        };

    // ── Purge ─────────────────────────────────────────────────────────────────

    private async Task PurgeAllAsync()
    {
        await Schedule.ClearAsync();
        await RefreshScheduleStatusAsync();
        CancelDayEdit();
        _importedMessage = _isArabic
            ? "تم حذف جميع البيانات. يُستخدم الجدول الافتراضي."
            : "All schedule data purged. Using built-in dummy schedule.";
        _parseResult = null;
        _csvText     = string.Empty;
    }

    // ── Screen picker ─────────────────────────────────────────────────────────

    private async Task DetectScreensAsync()
    {
        _screensDetected = true;
        _screens = await JS.InvokeAsync<List<ScreenInfo>?>("getAvailableScreens");
    }

    private async Task SetPreferredScreenAsync(int index)
    {
        _preferredScreen = index;
        await JS.InvokeVoidAsync("setPreferredScreen", index);
    }

    private async Task OpenDisplayOnScreen(int index) =>
        await JS.InvokeVoidAsync("openDisplayOnScreen", index);

    // ── Schedule list ─────────────────────────────────────────────────────────

    // ── List period: one day, one week (Mon–Sun) or one calendar month, today's by default ──
    private DateOnly PeriodEnd => _period switch   // exclusive
    {
        ListPeriod.Day  => _periodStart.AddDays(1),
        ListPeriod.Week => _periodStart.AddDays(7),
        _               => _periodStart.AddMonths(1),
    };

    private IEnumerable<DailyEntry> VisibleDays =>
        _days.Where(d => d.Date >= _periodStart && d.Date < PeriodEnd);

    private static DateOnly WeekStart(DateOnly d) => d.AddDays(-(((int)d.DayOfWeek + 6) % 7));

    private void ShowPeriodOf(DateOnly d) => _periodStart = _period switch
    {
        ListPeriod.Day  => d,
        ListPeriod.Week => WeekStart(d),
        _               => new DateOnly(d.Year, d.Month, 1),
    };

    private void SetView(ListPeriod period)
    {
        _period = period;
        ShowPeriodOf(DateOnly.FromDateTime(DateTime.Today));
    }

    private void MovePeriod(int step) => _periodStart = _period switch
    {
        ListPeriod.Day  => _periodStart.AddDays(step),
        ListPeriod.Week => _periodStart.AddDays(7 * step),
        _               => _periodStart.AddMonths(step),
    };

    private void GoToToday() => ShowPeriodOf(DateOnly.FromDateTime(DateTime.Today));

    // Copy the shown day / week / month into the next one. Days that already exist there are kept.
    private async Task DuplicatePeriodAsync()
    {
        _dayError = _manualSavedMessage = null;
        var source = VisibleDays.ToList();
        if (source.Count == 0)
        {
            _dayError = _isArabic ? "لا توجد أيام في هذه الفترة لتكرارها." : "No days in this period to duplicate.";
            return;
        }

        var existing = _days.Select(d => d.Date).ToHashSet();
        int copied = 0, alreadyThere = 0, noSuchDate = 0;
        foreach (var day in source)
        {
            var target = _period switch
            {
                ListPeriod.Day  => day.Date.AddDays(1),
                ListPeriod.Week => day.Date.AddDays(7),
                _               => day.Date.AddMonths(1),
            };
            // A 31st has no match in a shorter month (AddMonths would clamp it onto the 30th).
            if (_period == ListPeriod.Month && target.Day != day.Date.Day) { noSuchDate++;   continue; }
            if (existing.Contains(target))                                  { alreadyThere++; continue; }
            await Schedule.UpsertDayAsync(day with { Date = target });
            copied++;
        }

        await RefreshScheduleStatusAsync();
        MovePeriod(1);
        _manualSavedMessage = _isArabic
            ? $"تم نسخ {copied} يوم."
              + (alreadyThere > 0 ? $" تُرك {alreadyThere} يوم موجود مسبقاً." : "")
              + (noSuchDate   > 0 ? $" {noSuchDate} يوم لا يقابله تاريخ في الشهر التالي." : "")
            : $"Copied {copied} day(s)."
              + (alreadyThere > 0 ? $" Kept {alreadyThere} that already existed." : "")
              + (noSuchDate   > 0 ? $" {noSuchDate} had no matching date in the next month." : "");
    }

    private string DuplicatePeriodLabel => (_period, _isArabic) switch
    {
        (ListPeriod.Day,   true)  => "تكرار اليوم ←",
        (ListPeriod.Week,  true)  => "تكرار الأسبوع ←",
        (ListPeriod.Month, true)  => "تكرار الشهر ←",
        (ListPeriod.Day,   false) => "Duplicate day →",
        (ListPeriod.Week,  false) => "Duplicate week →",
        _                         => "Duplicate month →",
    };

    // Copy a day's times into the new-day row, dated the next free day after it.
    private void DuplicateDay(DailyEntry day)
    {
        var next = day.Date.AddDays(1);
        while (_days.Any(d => d.Date == next)) next = next.AddDays(1);
        _newDay             = DayDraft.From(day, next);
        _dayError           = null;
        _manualSavedMessage = null;
    }

    private static string TimeOf(DailyEntry day, PrayerName prayer) =>
        day.Prayers.FirstOrDefault(p => p.PrayerName == prayer)?.Adhan.ToString("HH:mm") ?? string.Empty;

    private static string TimeOf(DailyEntry day, SpecialTime type) =>
        day.Specials.FirstOrDefault(s => s.Type == type)?.Time.ToString("HH:mm") ?? string.Empty;

    // Next free date (after the last day, or today), times copied from the last day.
    private DayDraft NextNewDay()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (!_hasData) return new DayDraft { Date = today.ToString("yyyy-MM-dd") };
        var last = _days[^1];
        return DayDraft.From(last, last.Date >= today ? last.Date.AddDays(1) : today);
    }

    private void BeginEditDay(DailyEntry day)
    {
        _editDay           = DayDraft.From(day, day.Date);
        _confirmDeleteDate = null;
        _dayError          = null;
    }

    private void CancelDayEdit()
    {
        _editDay  = null;
        _dayError = null;
    }

    private async Task SaveDayAsync(DayDraft draft, bool isNew)
    {
        _manualSavedMessage = null;
        if (isNew && _days.Any(d => d.Date.ToString("yyyy-MM-dd") == draft.Date))
        {
            _dayError = _isArabic ? $"اليوم {draft.Date} موجود بالفعل — عدّله من القائمة." : $"{draft.Date} already exists. Edit it in the list.";
            return;
        }

        // Same rules as the CSV import: all 7 times, in chronological order.
        var parsed = CsvScheduleParser.Parse("Date,Fajr,Dhuhr,Asr,Maghrib,Isha,Imsak,Sunrise\n" + draft.ToCsvRow());
        if (!parsed.IsValid)
        {
            _dayError = string.Join(" ", parsed.Errors.Select(e => e.Replace("Row 2: ", string.Empty)));
            return;
        }

        await Schedule.UpsertDayAsync(parsed.Entries[0]);
        await RefreshScheduleStatusAsync();
        CancelDayEdit();
        ShowPeriodOf(parsed.Entries[0].Date);   // keep the saved day in view
        _manualSavedMessage = _isArabic ? $"تم حفظ يوم {draft.Date}." : $"Saved {draft.Date}.";
    }

    private async Task DeleteDayAsync(DateOnly date)
    {
        await Schedule.DeleteDayAsync(date);
        await RefreshScheduleStatusAsync();
        CancelDayEdit();
        _confirmDeleteDate  = null;
        _manualSavedMessage = _isArabic ? $"تم حذف يوم {date:yyyy-MM-dd}." : $"Deleted {date:yyyy-MM-dd}.";
    }

    // One editable row's text fields (date and times as typed).
    private sealed class DayDraft
    {
        public string Date = "", Fajr = "", Dhuhr = "", Asr = "", Maghrib = "", Isha = "", Imsak = "", Sunrise = "";

        public static DayDraft From(DailyEntry day, DateOnly date) => new()
        {
            Date    = date.ToString("yyyy-MM-dd"),
            Fajr    = TimeOf(day, PrayerName.Fajr),
            Dhuhr   = TimeOf(day, PrayerName.Dhuhr),
            Asr     = TimeOf(day, PrayerName.Asr),
            Maghrib = TimeOf(day, PrayerName.Maghrib),
            Isha    = TimeOf(day, PrayerName.Isha),
            Imsak   = TimeOf(day, SpecialTime.Imsak),
            Sunrise = TimeOf(day, SpecialTime.Sunrise),
        };

        public string ToCsvRow() => string.Join(',', Date, Fajr, Dhuhr, Asr, Maghrib, Isha, Imsak, Sunrise);
    }

    // ── Display helpers ───────────────────────────────────────────────────────

    private async Task EnterFullscreen() =>
        await JS.InvokeVoidAsync("enterFullscreen");

    private string GetPrayerLabel(PrayerName prayer) => _isArabic
        ? prayer switch
        {
            PrayerName.Fajr    => "الفجر",
            PrayerName.Dhuhr   => "الظهر",
            PrayerName.Asr     => "العصر",
            PrayerName.Maghrib => "المغرب",
            PrayerName.Isha    => "العشاء",
            _                  => prayer.ToString()
        }
        : prayer.ToString();

    private string GetDayName(DayOfWeek day) => _isArabic
        ? day switch
        {
            DayOfWeek.Monday    => "الاثنين",
            DayOfWeek.Tuesday   => "الثلاثاء",
            DayOfWeek.Wednesday => "الأربعاء",
            DayOfWeek.Thursday  => "الخميس",
            DayOfWeek.Friday    => "الجمعة",
            DayOfWeek.Saturday  => "السبت",
            DayOfWeek.Sunday    => "الأحد",
            _                   => day.ToString()
        }
        : day.ToString();
}

public sealed record ScreenInfo(
    int    Index,
    string Label,
    int    Width,
    int    Height,
    bool   IsPrimary,
    int    AvailLeft,
    int    AvailTop
);
