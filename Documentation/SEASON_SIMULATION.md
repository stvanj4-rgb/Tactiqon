# Tactiqon – Seasonal Player and Academy Simulation

## Seasonal world processing

`WorldSeasonProcessor` advances every club in the generated world once per season. It coordinates player development, individual retirement, academy age progression, promotion/release and new youth intake. A season number cannot be processed twice for the same generated world.

## Player development

Each active player has an individual development profile. Seasonal development uses:
- age and individual peak age;
- development rate and decline resistance;
- training quality;
- playing minutes.

Estimated potential influences development speed but is not a hard attribute ceiling. Players can exceed an estimate or fail to reach it. Attributes remain within 1–100.

A caller can supply `PlayerSeasonUsage` by player ID to override the baseline minutes and training quality. Players without explicit usage receive team-level AI defaults.

## Career endings and archive

Retirement is evaluated individually from age and the player's retirement-resistance profile. It becomes increasingly likely in the later thirties and early forties; age 45 is the exceptional upper boundary. Retired players are removed from active squads and preserved in the generated world's career archive.

## Squad progression

- U15: ages 12–15. A player reaching 16 moves to U19 if a place exists; otherwise the player is released.
- U19: ages 14–19. A player reaching 20 moves to an unlocked B-team, otherwise to the A-team if there is room; otherwise the player is released.
- A-team and B-team: minimum age 15.
- A-team maximum: 28. Other squads maximum: 25.
- B-team is locked by default and must be explicitly created/unlocked. It is not automatically active at every club. The promotion, finance and facility conditions that authorize this unlock will be connected to the club-progression system in a later stage.
- B-team match selection keeps the existing limit of three A-team players and excludes academy players.

## Annual academy intake

Every club receives an intake of up to six deterministic youth players each processed season. New players are aged 12–18 and are assigned to U15 or U19 according to age. Intake is skipped for a squad that has reached its capacity. The same seed, club and season produce the same cohort IDs and player profiles.


## Daily player and club simulation

The daily simulation is separate from the season rollover and can be called for each in-game calendar date.

- Every player has persistent fitness, morale, match sharpness, injury duration, appearances, minutes and last-match date.
- Match load reduces fitness according to minutes, intensity, stamina and age. Injury risk rises with heavy load, low fitness and age; the calculation is deterministic for a supplied seed, player and match date.
- Injured players cannot be assigned further match minutes. Daily recovery reduces injury duration and restores fitness; medical quality affects recovery.
- Training load trades off against recovery. Moderate training supports morale, while sharpness naturally declines without match exposure.
- Club dynamics track team morale, chemistry and a selected captain. Match outcomes influence team morale; chemistry is recalculated from team morale and the squad's player morale.
- AI squad selection ranks registered, active and match-fit players using ability, fitness, sharpness and morale. It does not alter squad registrations or override the manager's final selection.
- `WorldDailyProcessor` applies a daily update to all 340 clubs and records processed dates to prevent accidental duplicate day ticks.

The current match-load API is ready to be called by the future matchday controller. The existing aggregate match simulator does not yet produce individual player minutes or substitutions, so those values must be supplied by the matchday layer when it is implemented.


## Detailed matchday simulation

`MatchDaySimulator` now supports a player-based 90-minute match flow:

- The manager supplies an exact starting eleven, up to nine substitutes, planned substitutions and tactical sliders for each team.
- Lineups are checked against club registration, active career status, fitness and injury availability.
- Each match minute advances player minutes and creates deterministic match events: shots, goals, fouls, bookings, dismissals, corners, substitutions, half-time and full-time.
- Team match statistics include possession, shots, shots on target, corners, fouls, passing volume and discipline.
- Every named squad member receives an individual performance record with minutes, goals, assists, cards, shots and a 1–10 rating.
- Appearances and individual contributions are saved into the player's season and career history. Match load and injury risk are applied after the final whistle, and club morale/chemistry respond to the result.
- The match simulation is deterministic for the same clubs, lineups, tactics and seed.

The detailed engine is connected directly to league fixtures. A detailed result is stored against its fixture and updates the same league table as the legacy quick simulator; a fixture cannot be completed twice through either path. Tactical instructions can be changed at scheduled minutes, and each change appears in the match event timeline. Substitutions are limited to five players across no more than three stoppage windows.

## Full-world domestic competitions

`WorldCompetitionManager` creates all 25 domestic league seasons from the generated five-country world. Calling `PlayRound` advances the same round in every league:

- All 340 clubs participate in one scheduled match per round.
- The manager creates AI lineups from fit, registered first-team players, chooses a bench and plans up to three substitutions.
- AI tactical plans can change during the match; a user-managed club can supply its own lineup and starting tactics without AI tactical overrides.
- Every fixture is simulated through the detailed match engine. Results, event timelines and individual performances are retained by the league season.
- League tables update immediately and the world round is protected against duplicate processing.
- The round report summarizes matches, clubs, goals, events and player appearances.

This is the complete simulation layer for domestic league rounds. The next interface stage will expose the managed club's lineup, live tactical decisions, match clock, pause and speed controls, and match presentation. Goalkeeper-specific saves and richer positional/statistical events will also be expanded.

## Validation

In Unity, run **Tactiqon → Run Core Validation**. The checks include squad rules, youth generation, player development, individual retirement, promotion routes, complete world-season and daily updates, player condition and recovery, match lineups and substitutions, tactical changes, detailed player performances, and a complete first round across all 25 leagues and 340 clubs.


## Match presentation and post-match analysis

`MatchPlaybackSession` presents the deterministic match event timeline with a controllable match clock:

- Normal speed: each 45-minute half takes 90 real seconds (3 minutes total, excluding the half-time break).
- 2x speed: each half takes 45 seconds.
- 3x speed: each half takes 30 seconds.
- Playback can be paused and resumed. It automatically stops at half-time and waits for an explicit continuation.
- The displayed score and visible event list advance with the match clock. The authoritative final result becomes available at full-time.

Playback is intentionally a presentation layer over a completed simulation result. It does not claim that decisions made during replay can rewrite a result that has already been simulated. Live decisions that influence subsequent match simulation require a future incremental match engine.

`MatchTacticsPresets` provides balanced, high-press, possession, counter-attack, defensive and all-out-attack starting points. Every preset can be customized through the existing tactical sliders.

`MatchPostMatchReport` summarizes the final score, outcome, player of the match, top five performers, key events, shots, cards, substitutions and pass accuracy.
