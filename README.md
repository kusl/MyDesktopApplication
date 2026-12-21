# MyDesktopApplication

[![Build and Release](https://github.com/kusl/MyDesktopApplication/actions/workflows/build-and-release.yml/badge.svg)](https://github.com/kusl/MyDesktopApplication/actions/workflows/build-and-release.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

Country statistics app built with **Avalonia UI 12.2**, **.NET 11**, and **C# 15**. Desktop (Windows, Linux, macOS) and Android from one solution, with one shared UI layer. No ads, no payments, no tracking. Free forever.

## What's inside

Five screens, reachable from a bottom navigation bar:

- **Quiz** — the original head-to-head trivia: pick which of two countries ranks higher on population, area, GDP, HDI and more. Scores, streaks and accuracy persist.
- **Swipe** — "Tinder for countries". Like or dislike one country at a time by dragging the card or tapping the buttons. Every swipe is remembered and recent swipes count more, so your taste can change over time.
- **Match** — head-to-head preference. Tap the country you prefer; ratings update with an Elo system. Pairings favour close, informative matchups.
- **Ranks** — leaderboards for both games. Rows show the flag, name and score, and expand to reveal all known statistics for that country.
- **Data** — toggle sound and haptics, reset everything, and export or import your data to a file (no extra Android permissions; uses the system file picker).

The swipe and match games are independent of quiz right/wrong answers. See [docs/design-notes.md](docs/design-notes.md) for how the rankings are computed.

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
```

## Feedback

Every button gives feedback:

- **Sound:** short tones synthesised in code (`ToneSynthesizer`) — no audio assets, no audio packages. Cues: tap, correct, incorrect, like, dislike. Desktop plays them with `winmm` (`PlaySound`) on Windows, `afplay` on macOS, and the first available of `pw-play`, `paplay`, or `aplay` on Linux. Android uses `SoundPool`.
- **Haptics:** Android only (`Vibrator` / `VibratorManager`, requires the `VIBRATE` permission). Desktop has none.
- **Visual:** buttons scale down briefly while pressed, on every platform.

A single sound/haptics toggle lives on the Data screen and in the quiz footer (session only — no database change).

## Project Structure

```
src/
  MyDesktopApplication.Core            entities, interfaces, ranking + selection math (no UI, no IO)
  MyDesktopApplication.Infrastructure  EF Core SQLite, repositories, data import/export, OpenTelemetry
  MyDesktopApplication.Shared          view models, all views (ShellView + screens), converters, tone synthesis
  MyDesktopApplication.Desktop         Windows/Linux/macOS head
  MyDesktopApplication.Android         Android head
tests/
  MyDesktopApplication.Core.Tests
  MyDesktopApplication.Integration.Tests
  MyDesktopApplication.UI.Tests
```

One `.slnx`, one workflow, one build. Every view lives once in `Shared`; each platform head only hosts the shared `ShellView` and registers its own services (database path, feedback implementation).

## Build System

- `global.json` pins the .NET 11 SDK with `rollForward: latestFeature` and `allowPrerelease: true`, so a local `11.0.1xx` RC and newer builds both work. CI installs `11.0.x`.
- Central Package Management via `Directory.Packages.props`; common settings in `Directory.Build.props`.
- `TreatWarningsAsErrors` in Release.
- Android runs on **CoreCLR** (Mono was removed in .NET 11).
- Package and GitHub Action versions are kept current by Dependabot (NuGet and `github-actions`, weekly).

## Database

The app uses EF Core with SQLite. New installs create the full schema; existing databases are patched additively at startup (`AppDbInitializer`) so upgrading never loses saved progress.

## Dependencies

All MIT, Apache-2.0, or BSD. No package whose use depends on payment of any kind.

| | |
|---|---|
| UI | Avalonia 12.2.2 (Fluent2 theme) |
| MVVM | CommunityToolkit.Mvvm 8.4.2 |
| Data | EF Core SQLite 11.0.1 |
| Telemetry | OpenTelemetry 1.22.0 |
| Tests | xunit.v3 4.0.4, Shouldly 4.3.0, NSubstitute 6.2.0, coverlet 10.1.1 |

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
