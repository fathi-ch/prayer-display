# Prayer Display System

Prayer times display for a mosque screen, with an admin page for schedules, iqama times, reminders and display settings. Built with Blazor Server (.NET 10) and SQLite.

## Layout

```
src/
  PrayerDisplay.Domain           records and enums, no dependencies
  PrayerDisplay.Application      repository interfaces
  PrayerDisplay.Infrastructure   EF Core SQLite, display state, scheduling
  PrayerDisplay.Web              Blazor Server app (display + admin)
tests/
  PrayerDisplay.Tests            xUnit tests
scripts/                         build and deployment scripts
dummy_data.csv                   sample schedule for CSV import
```

## Requirements

- .NET 10 SDK

## Run locally

```bash
dotnet run --project src/PrayerDisplay.Web
```

Opens on http://localhost:5002. The display is at `/`, the admin schedule at `/admin/schedule`.

The SQLite database `prayer_display.db` is created on first run in the working directory and is not tracked in git. Import a schedule from the admin page using a CSV in the format of `dummy_data.csv`.

## Test

```bash
dotnet test
```

## Deploy

```bash
scripts/publish.sh              # self-contained linux-x64 build into ./Release
scripts/publish.sh /opt/prayer  # or a custom output folder
```

Then on the target machine:

```bash
cd Release
ASPNETCORE_URLS=http://0.0.0.0:5000 ./PrayerDisplay.Web
```

The database is created next to the executable. Republishing to the same folder keeps it. Back up `prayer_display.db` before upgrades.

## Configuration

| Setting | Where | Default |
|---|---|---|
| Database | `ConnectionStrings:PrayerDisplay` in `appsettings.json` or env `ConnectionStrings__PrayerDisplay` | `Data Source=prayer_display.db` |
| Listen URL | env `ASPNETCORE_URLS` | `http://localhost:5000` |
