# Tactiqon Runtime UI

The first runtime UI foundation uses Unity UI Toolkit and is generated from code, so it does not depend on hand-created scene prefabs.

## Current foundation
- Dark navy visual system with orange accent and football-green secondary accent.
- Touch-sized bottom navigation and scrollable mobile content.
- Initial navigable screens: Home, Squad, Tactics, Matches, Transfers, Academy, Finances, Competitions, Statistics, Club and Settings.
- Reusable cards, metrics, action buttons and player rows.
- An `ITactiqonUiDataSource` contract connecting the active career to presentation screens.
- The career match hub can simulate the next complete world matchday across all leagues, record the results, and present the managed club's match through a paced event replay.
- Match replay supports 1x/2x/3x playback, five-minute advances, a half-time break and a chronological event timeline.
- A clearly-labelled preview data source remains available when no career has been created.

## Career start
- A new career begins with a club-selection screen rather than a hard-coded team.
- The player can filter all 340 generated clubs by country and league, search by club name, inspect a simple squad-strength estimate and start with the selected club.
- The world is generated once at startup and reused when the career is created.

## Mobile interaction
- UI Toolkit buttons receive pointer/touch input through Unity's runtime panel.
- Navigation remains reachable at the bottom of the screen.
- Content scrolls vertically and shortcut groups wrap on narrower screens.
- All primary actions use large touch targets.

## Important current limitation
This is the first functional UI shell and visual prototype, not the finished production UI. Preview club/player values are demonstration data. Domain actions such as signing players, changing tactics, advancing a career and saving a game must be connected to application services before those controls can modify a real career. The live match pitch also needs to be placed into a game scene and connected to the match UI.
