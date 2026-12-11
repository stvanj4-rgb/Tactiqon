# Tactiqon visual direction and mobile interaction specification

## Visual direction: "Night Stadium"
- Primary background: deep navy (#071321).
- Main surfaces: navy-blue cards (#102238 / #17304A).
- Primary action and brand accent: energetic orange (#FF8A1F).
- Football / positive-state accent: green (#23B26D).
- Main text: near-white; secondary text: muted blue-grey.
- Rounded cards, clear hierarchy, restrained borders and high-contrast actions.
- The interface should feel like a premium football management game, not a generic mobile dashboard.

## Main navigation
Persistent bottom navigation:
1. Domů
2. Tým
3. Zápasy
4. Přestupy
5. Klub

The home hub links to the remaining departments: Akademie, Finance, Soutěže, Statistiky and Nastavení.

## Screen map
- Home: club overview, season objective, league position, finances, next fixture, inbox and department shortcuts.
- Squad: squad list, positions, player condition and ratings; later player detail and contract actions.
- Tactics: formation, player roles, team instructions and saved tactical presets.
- Matches: upcoming fixtures, match preparation, live match and post-match report.
- Transfers: market search, shortlist, scouting reports, offers and transfer history.
- Academy: U15/U19 squads, development and training.
- Finances: balance, budgets, payroll, income and expenses, sponsorships.
- Competitions: league tables, fixtures, cups and continental competitions.
- Statistics: team and player rankings, records and club history.
- Club: stadium, supporters, staff and commercial operations.
- Settings: graphics, audio, language and control preferences.

## Mobile interaction rules
- Persistent bottom navigation with large touch targets.
- Vertical scrolling for long lists and pages.
- Responsive wrapping for shortcut cards and action groups.
- Respect display cutouts and rounded-screen safe areas.
- Avoid hover-only actions; every action must be available by touch.
- Use confirmation sheets for irreversible actions such as accepting offers or releasing players.
- Keep primary match controls within comfortable thumb reach.
- Support portrait management screens and landscape match presentation.

## Current implementation boundary

The runtime UI Toolkit shell is created automatically and keeps its session object alive across scene changes. Its PanelSettings now loads a runtime theme stylesheet from Resources/TactiqonRuntimeTheme.uss.

The current bootstrap creates a deterministic generated world and a temporary initial career for the Valtorra top-division club valtorra_t1_c01. The following screens now read live objects from that generated career rather than hardcoded demonstration values:
- Home: club name, league position and points, next scheduled opponent, match round and club balance.
- Squad and player detail: generated first-team players, positions, ages, attributes, fitness, morale, contract dates, wages, estimated market value and career statistics.
- Competitions: current domestic league table.
- Finances: club balance, transfer budget, wage budget and recorded transactions.
- Club: stadium capacity and condition, supporter base and mood, club reputation.
- Statistics: first-team career goals and assists.

Important limitations: this is an in-memory runtime career created by the UI bootstrap, not yet a user-selected or saved career. Scene persistence is handled for the current app session only. Matchday progression, saving/loading, player transfers through the UI, tactical editing and the remaining department actions still need application-level workflows and must not be treated as completed merely because their screens exist.
