using PrayerDisplay.Domain.Data;
using PrayerDisplay.Domain.Models;

namespace PrayerDisplay.Infrastructure.Scheduling;

public sealed record CsvParseResult(
    bool IsValid,
    IReadOnlyList<string> Errors,
    IReadOnlyList<DailyEntry> Entries);

/// <summary>
/// Parses and validates a monthly prayer schedule CSV file.
///
/// Expected header (case-sensitive, comma-separated):
///   Date,Fajr,Dhuhr,Asr,Maghrib,Isha,Imsak,Sunrise
///
/// Time values: HH:mm (24-hour).
/// Date values: yyyy-MM-dd.
///
/// Validation rules enforced:
///   - Header must match exactly
///   - All 8 columns required on every data row
///   - Date must be a valid yyyy-MM-dd
///   - All times must be valid HH:mm
///   - Prayer order: Fajr &lt; Dhuhr &lt; Asr &lt; Maghrib &lt; Isha
///   - Imsak &lt; Fajr
///   - Fajr &lt; Sunrise
///   - No duplicate dates
///   - At least one data row
/// </summary>
public static class CsvScheduleParser
{
    private const string ExpectedHeader   = "Date,Fajr,Dhuhr,Asr,Maghrib,Isha,Imsak,Sunrise";
    private const string ExpectedHeaderAr = "التاريخ,الفجر,الظهر,العصر,المغرب,العشاء,الإمساك,الشروق";

    public static CsvParseResult Parse(string csvContent)
    {
        var errors  = new List<string>();
        var entries = new List<DailyEntry>();
        var seenDates = new HashSet<DateOnly>();

        var lines = csvContent
            .ReplaceLineEndings("\n")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(l => !l.StartsWith('#'))   // allow comment lines
            .ToList();

        if (lines.Count == 0)
        {
            errors.Add("File is empty.");
            return new CsvParseResult(false, errors, entries);
        }

        // Strip UTF-8 BOM if present (Excel adds it)
        var header = lines[0].TrimStart('﻿');
        // Normalise separator: some Excel locales use semicolons
        header = NormaliseSeparator(header);

        var isArabicHeader = string.Equals(header, ExpectedHeaderAr, StringComparison.Ordinal);
        if (!string.Equals(header, ExpectedHeader, StringComparison.Ordinal) && !isArabicHeader)
        {
            errors.Add($"Header mismatch. Expected:\n  {ExpectedHeader}\n  or: {ExpectedHeaderAr}\nGot:\n  {header}");
            return new CsvParseResult(false, errors, entries);
        }

        for (int i = 1; i < lines.Count; i++)
        {
            int rowNum = i + 1;
            var raw    = NormaliseSeparator(lines[i]);
            var cols   = raw.Split(',');

            if (cols.Length != 8)
            {
                errors.Add($"Row {rowNum}: expected 8 columns, found {cols.Length}.");
                continue;
            }

            // — Date —
            if (!DateOnly.TryParseExact(cols[0].Trim(), "yyyy-MM-dd", out var date))
            {
                errors.Add($"Row {rowNum}: '{cols[0]}' is not a valid date (expected yyyy-MM-dd).");
                continue;
            }

            if (!seenDates.Add(date))
            {
                errors.Add($"Row {rowNum}: duplicate date {date:yyyy-MM-dd}.");
                continue;
            }

            // — Prayer times —
            bool rowOk = true;
            TimeOnly fajr    = default, dhuhr  = default, asr    = default,
                     maghrib = default, isha    = default,
                     imsak   = default, sunrise = default;

            rowOk &= ParseTime(cols[1], "Fajr",    rowNum, errors, out fajr);
            rowOk &= ParseTime(cols[2], "Dhuhr",   rowNum, errors, out dhuhr);
            rowOk &= ParseTime(cols[3], "Asr",     rowNum, errors, out asr);
            rowOk &= ParseTime(cols[4], "Maghrib", rowNum, errors, out maghrib);
            rowOk &= ParseTime(cols[5], "Isha",    rowNum, errors, out isha);
            rowOk &= ParseTime(cols[6], "Imsak",   rowNum, errors, out imsak);
            rowOk &= ParseTime(cols[7], "Sunrise", rowNum, errors, out sunrise);

            if (!rowOk) continue;

            // — Chronological order —
            if (imsak   >= fajr)    errors.Add($"Row {rowNum}: Imsak ({imsak}) must be before Fajr ({fajr}).");
            if (fajr    >= sunrise) errors.Add($"Row {rowNum}: Fajr ({fajr}) must be before Sunrise ({sunrise}).");
            if (sunrise >= dhuhr)   errors.Add($"Row {rowNum}: Sunrise ({sunrise}) must be before Dhuhr ({dhuhr}).");
            if (fajr    >= dhuhr)   errors.Add($"Row {rowNum}: Fajr ({fajr}) must be before Dhuhr ({dhuhr}).");
            if (dhuhr   >= asr)     errors.Add($"Row {rowNum}: Dhuhr ({dhuhr}) must be before Asr ({asr}).");
            if (asr     >= maghrib) errors.Add($"Row {rowNum}: Asr ({asr}) must be before Maghrib ({maghrib}).");
            if (maghrib >= isha)    errors.Add($"Row {rowNum}: Maghrib ({maghrib}) must be before Isha ({isha}).");

            if (errors.Count > 0) continue;

            var prayers = new[]
            {
                new Prayer(PrayerName.Fajr,    fajr),
                new Prayer(PrayerName.Dhuhr,   dhuhr),
                new Prayer(PrayerName.Asr,     asr),
                new Prayer(PrayerName.Maghrib, maghrib),
                new Prayer(PrayerName.Isha,    isha),
            };

            var specials = new[]
            {
                new SpecialTimeEntry(SpecialTime.Imsak,   imsak),
                new SpecialTimeEntry(SpecialTime.Sunrise, sunrise),
            };

            entries.Add(new DailyEntry(date, prayers.AsReadOnly(), specials.AsReadOnly()));
        }

        if (entries.Count == 0 && errors.Count == 0)
            errors.Add("No valid data rows found.");

        return new CsvParseResult(errors.Count == 0, errors, entries);
    }

    private static bool ParseTime(string raw, string column, int row, List<string> errors, out TimeOnly result)
    {
        if (TimeOnly.TryParseExact(raw.Trim(), "HH:mm", out result))
            return true;

        errors.Add($"Row {row}: '{raw}' is not a valid HH:mm time for {column}.");
        result = default;
        return false;
    }

    private static string NormaliseSeparator(string line) =>
        line.Contains(';') ? line.Replace(';', ',') : line;
}
