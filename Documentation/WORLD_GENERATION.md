# Tactiqon – World Generation

## Current prototype scope

The first deterministic world generator is implemented in
`Assets/Tactiqon/Scripts/Domain/FootballWorldGenerator.cs`.

It creates:

- 5 fictional countries: Valtorra, Castelia, Germínie, Marevia and Lutavsko.
- 5 league tiers per country.
- 68 clubs per country and 340 clubs in total.
- 25 first-team players per club, for 8,500 generated senior players.
- Stable IDs for countries, leagues, clubs and players.
- Fictional club and player names.
- Position-aware core attributes on a 1–100 scale.
- A reproducible world when the same generation seed is used.

## League sizes

| Tier | Clubs per country | Matches per club |
|---|---:|---:|
| 1 | 16 | 30 |
| 2 | 16 | 30 |
| 3 | 14 | 26 |
| 4 | 12 | 22 |
| 5 | 10 | 18 |

## Relative football strength

The initial generation uses broad strength bands to reflect the approved world design:

1. Castelia and Germínie – strongest.
2. Valtorra – slightly below the two strongest countries.
3. Marevia – below Valtorra, with a credible upper tier.
4. Lutavsko – weakest overall.

Individual clubs and players vary around their country's and league tier's baseline.

## Academy and player development foundation

The first connected youth-development layer is now present:

- Every generated player receives an individual development profile with estimated attribute potential, development rate, peak age and decline resistance.
- Seasonal development responds to training quality and playing time, with individual growth and age-related decline.
- Every club owns separate first-team, B-team, U19 and U15 rosters.
- U15 registration is limited to ages 12–15; U19 to 14–19; A-team and B-team players must be at least 15.
- B-team match selection permits at most three first-team players and excludes academy players.
- A deterministic annual academy cohort generator creates new fictional players aged 12–18.

This is the domain/simulation foundation. The full season scheduler, academy scouting, training UI,
contracts, promotions/releases and AI club decisions are still future work.

## Important boundaries

This is a first-team world database prototype, not the finished simulation of the whole football ecosystem.
Academy age groups, B-teams, transfers, staff, finances, club histories, competition calendars,
European qualification and long-term world evolution will be added as connected systems.

The generator intentionally uses fictional names and does not rely on licensed real-world clubs or players.

## Validation

In Unity, run **Tactiqon → Run Core Validation**.

The validation checks the generated world size, league allocations, squad sizes, stable generation,
league schedules, match flow, league points and player career statistics.
