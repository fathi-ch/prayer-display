using PrayerDisplay.Domain.Data;
using PrayerDisplay.Infrastructure.Display;
using PrayerDisplay.Infrastructure.Scheduling;
using PrayerDisplay.Infrastructure.Time;
using PrayerDisplay.Web.Components;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddScoped<ICsvScheduleSource, DummyCsvScheduleSource>();
builder.Services.AddScoped<IPrayerScheduleBuilder, PrayerScheduleBuilder>();
builder.Services.AddScoped<IDisplayStateService, DisplayStateService>();
builder.Services.AddSingleton<ITimeProvider, SystemTimeProvider>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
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
