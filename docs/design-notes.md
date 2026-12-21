# Design notes

How the two preference games work, and why they are built the way they are.

## Data model

Two append-only tables record raw events, never aggregates:

- `SwipeVotes` — one row per swipe: country code, liked (yes/no), timestamp.
- `MatchVotes` — one row per head-to-head pick: winner code, loser code, timestamp.

Leaderboards are **derived** from these events, so nothing can drift out of sync, exports are a faithful copy of history, and imports rebuild the standings exactly. Both tables are added to existing databases at startup without a migration (`AppDbInitializer` runs `CREATE TABLE IF NOT EXISTS` on SQLite only), so upgrades keep prior quiz progress.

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
- **Match** picks the least-rated country first, then an opponent close to it in current Elo, so matchups stay meaningful instead of lopsided. `CountrySelector.NextMatch`.

All four services are in `MyDesktopApplication.Core` with no UI or IO dependencies, and are unit-tested with seeded randomness.

## Releases

Each platform (six desktop RIDs plus Android) builds and uploads to the GitHub release on its own. A release is created once per run after tests pass; platforms attach their assets independently. If a runner is unavailable — GitHub's macOS capacity, for example — the other platforms still ship a full (never pre-) release rather than blocking on it.
