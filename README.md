# MyDesktopApplication

[![Build and Release](https://github.com/kusl/MyDesktopApplication/actions/workflows/build-and-release.yml/badge.svg)](https://github.com/kusl/MyDesktopApplication/actions/workflows/build-and-release.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

Country statistics app built with **Avalonia UI 12.2**, **.NET 11**, and **C# 15**. Desktop (Windows, Linux, macOS) and Android from one solution, with one shared UI layer. No ads, no payments, no tracking. Free forever.

## What's inside

Five screens, reachable from a bottom navigation bar:

- **Quiz**: pick which of two countries ranks higher on population, area, GDP, HDI and more. Scores, streaks, accuracy and the chosen topic persist.
- **Swipe**: like or pass on one country at a time. Drag the card, tap the buttons or use the arrow keys. Recent swipes count more, so your taste can change over time.
- **Match**: tap the country you prefer. Ratings update with an Elo system, and pairings favour close, informative matchups.
- **Ranks**: leaderboards for both games. Rows show rank, flag, name and score, and expand to reveal every known statistic.
- **Data**: settings, context readiness, backup export and import, and a full reset.

The swipe and match games are independent of quiz answers. See [docs/design-notes.md](docs/design-notes.md) for how the rankings, the data model and the context capture work.

### Keyboard

| Screen | Keys |
|--------|------|
| Quiz | `1` / `2` to answer, `N` or `Enter` for the next question |
| Swipe | `←` nope, `→` like |
| Match | `←` or `↑` first country, `→` or `↓` second country |
| Everywhere | `Esc` closes a dialog, then goes back to the quiz |

## Downloads

| Platform | Architecture | Download |
|----------|--------------|----------|
| Windows | x64, ARM64 | [latest release](https://github.com/kusl/MyDesktopApplication/releases/latest) |
| Linux | x64, ARM64 | [latest release](https://github.com/kusl/MyDesktopApplication/releases/latest) |
| macOS | x64 (Intel), ARM64 (Apple Silicon) | [latest release](https://github.com/kusl/MyDesktopApplication/releases/latest) |
| Android 7.0+ (API 24) | APK | [latest release](https://github.com/kusl/MyDesktopApplication/releases/latest) |

Android: point [Obtainium](https://github.com/ImranR98/Obtainium) at the releases. `versionCode` is the CI run number.

Each platform is built and released independently. If one platform's runner is unavailable or times out, the others still ship as a full release.

## Quick Start

```bash
dotnet restore
dotnet build
dotnet run --project src/MyDesktopApplication.Desktop
```

Android (requires the workload):

```bash
dotnet workload install android
dotnet build src/MyDesktopApplication.Android -c Release
```

## Run Tests

```bash
dotnet test
dotnet test --coverlet
```

The second command also collects code coverage. Integration tests use real SQLite files in the temporary folder, and layout tests run the real views without a display through `Avalonia.Headless`.

## Your data

Every quiz answer, swipe and matchup is stored as its own record and never changed afterwards. Each record has a UUIDv7 id and a UTC timestamp.

- **Export** as JSON or as a SQLite database. Both hold your whole history. File names use UTC: `countryquiz-data-2026-12-22-08-45-00.json`.
- **Import** either kind with the same button. Importing only adds records that are missing. It never changes or deletes what is already there, so importing the same file twice is harmless. Files from earlier versions still import.
- **Reset all data** is the only thing that deletes history. It asks first, and it keeps your settings.
- Android cloud backup is off (`allowBackup="false"`). Export a file if you want a backup.

**Exports contain your saved locations** if context capture is on and you allowed location. Think about that before you share one.

## Context capture

Each record can also save the moment around it: location, one reading from each of ten sensors, battery level and connection type. Everything stays on the device. Telemetry only counts how each capture went, never a coordinate or a reading.

- Turn it off on the Data screen at any time. Records then say `DisabledInSettings`.
- Android asks for location and activity recognition (used for the step counter) only when you tap the button on the Data screen. The app works the same if you say no.
- Desktop reads battery and network. Location and sensors are recorded as `Unavailable`.
- The Data screen shows the exact status of each source.

## Feedback

- **Sound**: short bell tones synthesised in code (`ToneSynthesizer`), with no audio assets or packages. Desktop plays them with `winmm` on Windows, `afplay` on macOS, and the first available of `pw-play`, `paplay` or `aplay` on Linux. Android uses `SoundPool` at media volume.
- **Vibration**: Android only. It uses the richest effect the device supports, from composed primitives down to plain timing patterns.
- **Motion**: cards tilt, lift and spring back, and good answers set off sparks. **Reduce motion** replaces this with short fades.

Sound, vibration, reduced motion and context capture are separate switches on the Data screen, and they persist.

## Project Structure

```
src/
  MyDesktopApplication.Core            entities, UUIDv7, context model, ranking + selection math (no UI, no IO)
  MyDesktopApplication.Infrastructure  EF Core SQLite, repositories, JSON + SQLite backup, desktop context, OpenTelemetry
  MyDesktopApplication.Shared          view models, all views, custom controls, theme, tone synthesis
  MyDesktopApplication.Desktop         Windows/Linux/macOS head
  MyDesktopApplication.Android         Android head: sensors, location, permissions, haptics
tests/
  MyDesktopApplication.Core.Tests
  MyDesktopApplication.Integration.Tests
  MyDesktopApplication.UI.Tests
```

One `.slnx`, one workflow, one build. Every view lives once in `Shared`; each platform head only hosts the shared `ShellView` and registers its own services (database path, feedback, context capture, permissions).

## Build System

- `global.json` pins SDK `11.0.100` with `rollForward: latestFeature`, so `11.0.100` and newer feature bands both work. CI installs `11.0.x`.
- Central Package Management via `Directory.Packages.props`; common settings in `Directory.Build.props`.
- `TreatWarningsAsErrors` in Release only. Run `dotnet build -c Release` before pushing to see what CI will see.
- CI builds Android with Java 25.
- Android runs on **CoreCLR** (Mono was removed in .NET 11).
- Package and GitHub Action versions are kept current by Dependabot (NuGet and `github-actions`, weekly).

## Database

The app uses EF Core with SQLite. New installs create the full schema. Existing databases are upgraded once at startup (`SchemaUpgrader`, tracked with `PRAGMA user_version`), so saved progress survives.

## Dependencies

All MIT, Apache-2.0, or BSD. No package whose use depends on payment of any kind.

| | |
|---|---|
| UI | Avalonia 12.2.2 (Fluent2 theme) |
| MVVM | CommunityToolkit.Mvvm 8.4.2 |
| Data | EF Core SQLite 11.0.1 |
| Telemetry | OpenTelemetry 1.22.0 |
| Tests | xunit.v3 4.0.4, Shouldly 4.3.0, NSubstitute 6.2.0, Avalonia.Headless 12.2.2, coverlet.MTP 10.1.1 |

## Supported Platforms

| Platform | Status |
|----------|--------|
| Windows x64 / ARM64 | ✅ |
| Linux x64 / ARM64 | ✅ |
| macOS x64 / ARM64 | ✅ |
| Android 7.0+ | ✅ |
| iOS | ❌ (requires Apple Developer account — $99/year) |

## License

MIT License — free for any use. All dependencies are MIT, Apache-2.0, BSD, or Public Domain licensed.
