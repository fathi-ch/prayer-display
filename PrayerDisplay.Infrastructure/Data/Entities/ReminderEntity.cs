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
}
