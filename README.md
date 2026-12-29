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

## Install on the display machine

```bash
export RAW_URL=https://raw.githubusercontent.com/fathi-ch/prayer-display/main/scripts/install.sh
curl -fsSL $RAW_URL | sudo bash
```

The admin password is `imam`. To set another one at install time:

```bash
curl -fsSL $RAW_URL | sudo ADMIN_PASSWORD='secret' bash
```

This downloads the latest release and installs a systemd service that starts on boot and restarts on crash. A timer checks for a new release every night at 01:30 and installs it. If the new version does not answer within 90 seconds, it rolls back to the previous one. Run `sudo prayer-display-update` to update now.

It also sets `http://localhost:5000` as the home page, startup page and a "Prayer Display" bookmark in Chrome, Chromium, Brave, Edge and Firefox through system policies (`/etc/opt/chrome`, `/etc/chromium`, `/etc/brave`, `/etc/opt/edge`, `/etc/firefox`). An existing Firefox `policies.json` is not overwritten. Flatpak browsers ignore these policies.

| Path | Contents | Touched by updates |
|---|---|---|
| `/opt/prayer-display/app` | current release | yes |
| `/var/lib/prayer-display/prayer_display.db` | database | no |
| `/etc/prayer-display.env` | `AdminPassword`, `ASPNETCORE_URLS` (default port 5000) | no |

Logs: `sudo journalctl -u prayer-display -f`. To move an existing database, stop the service and copy it to `/var/lib/private/prayer-display/`.

### Delete and reinstall

`-d` deletes the app, database, config, password, services and browser settings. **There is no backup**, so export or copy anything you need first.

```bash
export RAW_URL=https://raw.githubusercontent.com/fathi-ch/prayer-display/main/scripts/install.sh
curl -fsSL $RAW_URL | sudo bash -s -- -d   # delete everything
curl -fsSL $RAW_URL | sudo bash            # install again
```

On a machine where the install worked, `sudo prayer-display-update -d` also deletes everything.

If the install fails, the last line says at which step. An interrupted download resumes when you run the install command again.

The new database is empty, so import the schedule CSV again at `http://localhost:5000/admin/schedule`. Until then the app uses placeholder times.

After Isha the display shows the time of tomorrow's Fajr. The screen goes black for 8 minutes after each iqama. It also goes black overnight if **Night sleep** is turned on in the admin page (off by default).

## Manual build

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

## Releases

Every merge to `main` runs `.github/workflows/release.yml`. It runs the tests, bumps the patch version from the latest `v*` tag (the first release is `0.1.0`), and creates a GitHub release with a `linux-x64` tarball. To bump the minor or major version, push a tag by hand, for example `git tag v0.2.0 && git push origin v0.2.0`. The next merge continues from that tag.

## Configuration

| Setting | Where | Default |
|---|---|---|
| Database | `ConnectionStrings:PrayerDisplay` in `appsettings.json` or env `ConnectionStrings__PrayerDisplay` | `Data Source=prayer_display.db` |
| Listen URL | env `ASPNETCORE_URLS` | `http://localhost:5000` |
| Admin password | `AdminPassword` in `appsettings.json` or env `AdminPassword` | required, app will not start without it |

Updates overwrite `appsettings.json`. On the deployed machine, set values in `/etc/prayer-display.env` so they survive updates.
