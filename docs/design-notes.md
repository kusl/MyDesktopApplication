# Design notes

How the games, the data and the screens work, and why they are built the way they are.

## Data model

Three append-only tables record raw events, never aggregates:

- `QuizAnswers`: topic, both countries, the selected and the correct one, right or wrong.
- `SwipeVotes`: country and liked (yes/no).
- `MatchVotes`: winner and loser.

Every event has a UUIDv7 id, a UTC timestamp and a context snapshot. Leaderboards are **derived** from these events, so nothing can drift out of sync, exports are a faithful copy of history, and imports rebuild the standings exactly.

`GameStates` keeps what events cannot tell: the current game, the high score, the best streak and the chosen topic. Lifetime totals are the events plus `LegacyCorrect` / `LegacyAnswered`, which hold answers given before they were stored one by one. `AppSettings` holds the switches on the Data screen.

### Ids and timestamps

`Uuid7Generator` puts a 12-bit counter in `rand_a`. Within one millisecond, or when the clock steps back, the counter goes up instead of the id going down. If it overflows, the next id borrows the next millisecond.

All timestamps are `DateTimeOffset` in UTC, stored and exported as `yyyy-MM-ddTHH:mm:ss.fffffffZ`. The text sorts in time order, so SQLite can index it directly.

### Upgrades

`SchemaUpgrader` runs once per database in one transaction. It adds missing tables and columns, rewrites old timestamps with a `Z`, and replaces old random ids. The replacement ids are computed from the content of the record, so an old JSON export and an upgraded database give the same record the same id, and importing one into the other adds no duplicates.

## Backup and merge

Both formats go through the same `HistoryMerger`: insert events whose id is not known yet, then let `GameStateReconciler` recompute the totals. High score and best streak take the higher value. Everything happens in one transaction.

- **JSON** (format version 2) carries metadata, settings, game state, all events and their context. Version 1 files are still accepted.
- **SQLite** export uses `VACUUM INTO`, which gives one clean file without touching the live database. Import works on a temporary copy: check the header, run `PRAGMA quick_check`, check version and schema, upgrade the copy if it is old, then merge.

Both return an `ImportOutcome` union, so every caller has to handle the rejected case. A backup's settings are included for reference, but an import does not change the settings on the device.

## Context capture

A snapshot has four groups: location, ten sensors, battery and network. Each reading carries a `CaptureStatus`, and it has values only when the status is `Captured`. The constructors enforce this, so missing data can never look like a zero.

`ContextSnapshotProvider` keeps this away from the player:

- Location is prefetched when a game screen opens and reused for up to five minutes.
- Sensors are sampled once with an 800 ms limit, and the listeners are removed right after.
- Taps that arrive while a snapshot is being taken share it.
- `ActionRecorder` takes the event immediately and saves it in the background, in order. Going to the background or closing the app cuts a waiting capture short instead of losing the event.
- A failed save shows a notice on screen.

Snapshots are stored as one JSON column, which SQLite can query with `json_extract`.

## Swipe ranking (recency-weighted)

Each country's score is the sum of its swipes, where a like is `+1`, a dislike is `-1`, and each swipe is weighted by age with a seven-day half-life:

```
weight(age) = 2 ^ (-age_in_days / 7)
score       = Σ weight * (liked ? +1 : -1)
```

A like today counts ~1.0; the same like a week ago counts ~0.5; two weeks ago ~0.25. So liking Mali today and disliking it five days later tilts its score negative, and the standings keep moving as your taste changes. Raw like/dislike counts are kept for display. Pure function: `SwipeRankingService.Rank`.

## Match ranking (Elo)

Head-to-head picks feed a standard Elo system (start 1500, K = 32), replayed in chronological order:

```
expectedWin = 1 / (1 + 10 ^ ((loserRating - winnerRating) / 400))
winner += K * (1 - expectedWin)
loser  -= K * (1 - expectedWin)
```

Elo is self-correcting: a country you keep picking rises, one you keep rejecting falls, and recent results move the current rating most. Pure functions: `EloRatingService.Rate` / `Apply`.

## "Method to the madness" — what gets shown next

Questions are not uniform random:

- **Swipe** shows the countries you have seen least recently (and never-seen first), with randomness inside that pool, so coverage is broad and nothing repeats back-to-back. `CountrySelector.NextSwipe`.
- **Match** picks the least-played country first, then an opponent close to it in current Elo, so matchups stay meaningful instead of lopsided. `CountrySelector.NextMatch`.

The ranking and selection functions are in `MyDesktopApplication.Core` with no UI or IO dependencies, and are unit-tested with seeded randomness.

## Screens and motion

The look is a night atlas: deep navy, a warm sun accent, and meridian lines drawn in code. Colours, icons and control themes live in `Styles/AppTheme.axaml`.

- `SwipeCard` runs a small spring simulation. Drag distance sets the tilt, the shadow and the opacity of the LIKE and NOPE stamps. Buttons and arrow keys launch the same flight as a drag.
- `VersusPanel` puts two cards side by side when there is room, and stacks them when there is not.
- `CelebrationCanvas` draws sparks and a banner. `Reveal` animates expanding rows. Both share `FrameLoop`, which stops as soon as nothing moves.
- Quiz topics are radio buttons with their own theme, because a list box brings its own selection line.

**Reduce motion** removes tilt, sparks, shaking and scaling, and keeps short fades.

## Telemetry

OpenTelemetry counts questions, answers, swipes, matchups, context captures by status, exports, imports, setting changes and failed saves. It records statuses and counts only, never locations, sensor values or file names.

## Releases

Each platform (six desktop RIDs plus Android) builds and uploads to the GitHub release on its own. A release is created once per run after tests pass; platforms attach their assets independently. If a runner is unavailable — GitHub's macOS capacity, for example — the other platforms still ship a full (never pre-) release rather than blocking on it.
