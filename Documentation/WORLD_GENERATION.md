# Tactiqon – World Generation

## Current prototype scope

The deterministic world generator creates:
- 5 fictional countries: Valtorra, Castelia, Germínie, Marevia and Lutavsko.
- 5 league tiers per country.
- 68 clubs per country and 340 clubs in total.
- 25 first-team players per club, for 8,500 generated senior players.
- Stable IDs, fictional names and position-aware attributes on a 1–100 scale.
- Reproducible results when the same generation seed is used.

## League sizes

| Tier | Clubs per country | Matches per club |
|---|---:|---:|
| 1 | 16 | 30 |
| 2 | 16 | 30 |
| 3 | 14 | 26 |
| 4 | 12 | 22 |
| 5 | 10 | 18 |

## Relative football strength

1. Castelia and Germínie – strongest.
2. Valtorra – slightly below the two strongest countries.
3. Marevia – below Valtorra, with a credible upper tier.
4. Lutavsko – weakest overall.

## Country-specific player names

Senior squads and academy intake use the same country-specific name database:

- Valtorra: English and Scandinavian first names and surnames.
- Castelia: Spanish first names and surnames.
- Germínie: German first names and surnames.
- Marevia: Italian and Balkan first names and surnames.
- Lutavsko: Czech, Polish and Ukrainian first names and surnames.

The country ID is passed into both senior-player generation and every annual academy cohort, so youth players follow the same national naming style as their club.

## Player and academy simulation

The connected seasonal simulation is documented in [SEASON_SIMULATION.md](SEASON_SIMULATION.md). It includes individual development, age-related decline, individual retirement, squad progression, yearly youth intake and a world-wide season processor.

## Important boundaries

This is still a simulation foundation rather than a finished playable management game. Transfer negotiations, contracts, detailed scouting, staff effects, training facilities, club finances, competition calendars and the user interface remain separate development stages.

The generator intentionally uses fictional names and does not rely on licensed real-world clubs or players.

## Validation

In Unity, run **Tactiqon → Run Core Validation**. The editor validation covers world generation, league allocation, season schedules, match flow, tables, career statistics and the seasonal academy/player systems.
