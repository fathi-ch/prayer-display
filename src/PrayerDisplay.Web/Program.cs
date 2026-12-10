using Microsoft.EntityFrameworkCore;
using PrayerDisplay.Application.Repositories;
using PrayerDisplay.Infrastructure.Data;
using PrayerDisplay.Infrastructure.Display;
using PrayerDisplay.Infrastructure.Repositories;
using PrayerDisplay.Infrastructure.Scheduling;
using PrayerDisplay.Infrastructure.Time;
using PrayerDisplay.Web;
using PrayerDisplay.Web.Components;

var builder = WebApplication.CreateBuilder(args);

AdminPassword.Configure(builder.Configuration["AdminPassword"]);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddDbContext<PrayerDisplayDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("PrayerDisplay") ?? "Data Source=prayer_display.db"));

builder.Services.AddScoped<ICsvScheduleSource,        SqliteScheduleSource>();
builder.Services.AddScoped<IPrayerScheduleBuilder,    PrayerScheduleBuilder>();
builder.Services.AddScoped<IDisplayStateService,      DisplayStateService>();
builder.Services.AddScoped<IIqamaSettingsRepository,  SqliteIqamaSettingsRepository>();
builder.Services.AddScoped<IPrayerOverrideRepository, SqlitePrayerOverrideRepository>();
builder.Services.AddScoped<IDailyScheduleRepository,  SqliteDailyScheduleRepository>();
builder.Services.AddScoped<IReminderRepository,        SqliteReminderRepository>();
builder.Services.AddScoped<IDisplaySettingsRepository,  SqliteDisplaySettingsRepository>();
builder.Services.AddScoped<IRawatibSettingsRepository,  SqliteRawatibSettingsRepository>();
builder.Services.AddSingleton<ITimeProvider,          SystemTimeProvider>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PrayerDisplayDbContext>();
    await DatabaseInitializer.InitializeAsync(db);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>()
   .AddInteractiveServerRenderMode();

app.MapGet("/test-schedule", async (IPrayerScheduleBuilder builder) =>
{
    var today = DateOnly.FromDateTime(DateTime.Now);
    var schedule = await builder.BuildEntryAsync(today);
    return Results.Ok(schedule);
});

app.Run();
