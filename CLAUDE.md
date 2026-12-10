# PrayerDisplaySystem — Claude Context

## Project Overview
Blazor Server (.NET 10) prayer times display for a mosque. Projects live in `src/`, tests in `tests/`, deployment scripts in `scripts/`. Clean architecture:
- `PrayerDisplay.Domain` — pure records, no deps
- `PrayerDisplay.Application` — repository interfaces only
- `PrayerDisplay.Infrastructure` — EF Core SQLite, display state, scheduling
- `PrayerDisplay.Web` — Blazor Server interactive app (SignalR)

NuGet dependencies (all in Infrastructure): `Microsoft.EntityFrameworkCore.Sqlite v10.0.8`, plus a security pin `SQLitePCLRaw.bundle_e_sqlite3 v2.1.14` (EF's transitive 2.1.11 is flagged by GHSA-2m69-gcr7-jv3q). Remove the pin once EF ships a fixed dependency.

## Key Architectural Facts

### Blazor Server specifics
- All pages use `@rendermode InteractiveServer`
- Timer-driven UI updates require `InvokeAsync(StateHasChanged)` — never call `StateHasChanged()` directly from a non-UI thread
- JS interop via `IJSRuntime` — all functions live in `wwwroot/js/site.js`
- `localStorage` used for: `lang`, `hijriOffset`, `preferredScreen`

### Data layer
- SQLite DB path: `Data Source=prayer_display.db` (relative, works for web)
- `DatabaseInitializer.InitializeAsync()` on startup: `EnsureCreatedAsync()` plus idempotent `ALTER TABLE` patches for columns added later (no EF migrations yet). New columns go there, and existing installs keep their data
- `PrayerName` enum starts at **1** (Fajr=1…Isha=5) — EF Core `HasData()` rejects PK=0
- All repositories are `Scoped`; `ITimeProvider` is `Singleton`
- `DisplayStateService.GetStateAsync()` is called on every 10s tick — it reads all per-prayer settings fresh each call (no caching needed)

### Razor / CSS patterns
- `@{ var x = ...; }` (no `@`) at start of `else {}` block before any HTML output causes **RZ1010** — hoist the declaration before the `@if` instead
- `@bind` on `type="date"` or `type="time"` with a `string` field fails — use `value="@field" @onchange="e => field = e.Value?.ToString() ?? string.Empty"` pattern
- Static assets served via `_content/` prefix when in a Razor Class Library

### JS interop surface (`site.js`)
| Function | Notes |
|---|---|
| `getLang` / `setLang` | localStorage |
| `getHijriOffset` / `setHijriOffset` | localStorage |
| `watchHijriOffset(dotnetRef)` | cross-tab `storage` event → calls `OnHijriOffsetChanged` JSInvokable |
| `getPreferredScreen` / `setPreferredScreen` | localStorage |
| `getAvailableScreens` | Window Management API — returns `null` if unsupported, `[]` if denied |
| `openDisplayOnScreen(index)` | opens popup on specific monitor |
| `autoScale` | sets `--vs-scale/--vs-w/--vs-h` on `<html>` (1080 base height, min 1440 base width); CSS on `.viewport-scale` reads them, so re-created elements stay scaled |
| `enterFullscreen` / `initAutoFullscreen` | `requestFullscreen` with `.catch(() => {})`. Double-click enters. A global `contextmenu` listener shows an "Exit" button while fullscreen |
| `checkResolution` | shows overlay if < 1280×720 |

---

## Android / MAUI Blazor Hybrid — Research Findings

**Decision**: MAUI Blazor Hybrid is the correct approach for a standalone Android app (no server required). Estimated effort: ~1 week.

### Architecture
Extract shared components into a Razor Class Library, then create a MAUI project that hosts the same components in an Android WebView:

```
Domain → Application → Infrastructure
                              ↓
               PrayerDisplay.Components  (Razor Class Library — NEW)
                     ↙              ↘
       PrayerDisplay.Web       PrayerDisplay.Maui  (MAUI — NEW)
       (Blazor Server)         (Android standalone)
```

### RCL project file (`net10.0;net10.0-android`)
```xml
<Project Sdk="Microsoft.NET.Sdk.Razor">
  <PropertyGroup>
    <TargetFrameworks>net10.0;net10.0-android</TargetFrameworks>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="..\PrayerDisplay.Application\..." />
    <ProjectReference Include="..\PrayerDisplay.Infrastructure\..." />
  </ItemGroup>
</Project>
```

### MAUI project key points
- SDK: `Microsoft.NET.Sdk` with `<UseMaui>true</UseMaui>`
- Target: `net10.0-android`
- NuGet: `Microsoft.Maui.Controls`, `Microsoft.AspNetCore.Components.WebView.Maui`
- Pre-requisite: `dotnet workload install maui-android`

### SQLite path on Android
```csharp
// In MauiProgram.cs — NOT relative path
var dbPath = Path.Combine(FileSystem.AppDataDirectory, "prayer_display.db");
builder.Services.AddDbContext<PrayerDisplayDbContext>(opt =>
    opt.UseSqlite($"Data Source={dbPath}"));
```

### CDN assets (Bootstrap + Google Fonts)
Web uses CDN links. Android must bundle locally:
- Download Bootswatch Darkly CSS → `Maui/wwwroot/css/bootstrap/bootstrap.min.css`
- Download WOFF2 files (Amiri, Cairo, Cinzel, Rajdhani) → `Maui/wwwroot/css/fonts/`
- Create `fonts.css` with `@font-face` declarations

Use `ILayoutResourceProvider` interface to inject the right `<link>` tags per host:
- Web implementation: CDN `<link>` tags
- MAUI implementation: local file `<link>` tags

### `@rendermode InteractiveServer`
Remove from pages in the RCL. Apply at `<RouteView>` level in `Routes.razor` (Web only). MAUI Blazor Hybrid has no render mode — components run in-process.

### JS interop on Android — what works, what doesn't
| Function | Android WebView behaviour |
|---|---|
| `localStorage` | ✅ Works |
| `autoScale` | ✅ Works |
| `requestFullscreen` | ⚠ Silently rejected — already wrapped in `.catch(() => {})` |
| `getAvailableScreens` | ✅ Returns `null` (no `getScreenDetails` in WebView) — Admin shows "not supported" |
| `watchHijriOffset` storage event | ⚠ Never fires (single WebView, no cross-tab) — harmless |

**`site.js` requires zero changes** — all edge cases are already handled gracefully.

### Routes.razor in Web (after RCL extraction)
```razor
<Router AppAssembly="typeof(App).Assembly"
        AdditionalAssemblies="new[] { typeof(PrayerDisplay.Components.Components.Pages.Home).Assembly }">
    <Found Context="routeData">
        <RouteView RouteData="routeData" DefaultLayout="typeof(MainLayout)"
                   @rendermode="InteractiveServer" />
    </Found>
</Router>
```
`AdditionalAssemblies` is required because routable pages live in the RCL assembly, not the Web assembly.

### MAUI host page (`wwwroot/index.html`)
```html
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0, maximum-scale=1.0, user-scalable=no" />
    <title>Prayer Display</title>
    <base href="/" />
</head>
<body>
    <div id="app">Loading...</div>
    <script src="_framework/blazor.webview.js" autostart="false"></script>
</body>
</html>
```
Use `blazor.webview.js` (not `blazor.web.js`) for MAUI. CSS/JS are injected by `MainLayout` via `_content/` paths.
