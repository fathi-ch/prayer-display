namespace PrayerDisplay.Infrastructure.Data.Entities;

public class ReminderEntity
{
    public int    Id        { get; set; }
    public int    Category  { get; set; }
    public string TextAr    { get; set; } = string.Empty;
    public string TextEn    { get; set; } = string.Empty;
    public int    SortOrder { get; set; }
    public bool    IsEnabled { get; set; } = true;
    public string? Icon      { get; set; }
    public int     Kind      { get; set; } = 1; // ReminderKind.Notice
    public string? Source    { get; set; }
    public int     Days      { get; set; }      // ReminderDays flags, 0 = every day
}
