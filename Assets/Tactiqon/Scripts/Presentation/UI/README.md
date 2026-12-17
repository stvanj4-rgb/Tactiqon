# Tactiqon Runtime UI

The first runtime UI foundation uses Unity UI Toolkit and is generated from code, so it does not depend on hand-created scene prefabs.

## Current foundation
- Dark navy visual system with orange accent and football-green secondary accent.
- Touch-sized bottom navigation with five primary destinations: Home, Squad, Matches, Transfers and More; secondary management screens are grouped in the dedicated More menu.
- The More menu groups club operations, sporting management, competitions, analytics and settings instead of hiding secondary destinations behind unrelated screens.
- Initial navigable screens: Home, Squad, Tactics, Matches, Transfers, Academy, Finances, Competitions, Statistics, Club and Settings.
- Reusable cards, metrics, action buttons and player rows.
- The first-team squad supports live name search, filtering by playing position and sorting by overall rating, name or age.
- Player profiles present all seven core skill groups and 30 individual subskills, position-weighted OVR and estimated potential, technical and mental development, personality, playing tendencies, strengths/weaknesses, fitness, morale and career history.
- The academy screen reads the active club's U19 and U15 squads, ranks prospects by estimated potential, shows age/position/OVR and opens the selected youth player's full profile.
- The transfer market is connected to the active career's transfer service: it displays contracted players and free agents, supports search, submits financially validated offers, processes incoming offer decisions and accepted transfers, signs eligible free agents, and manages loans, recalls and extensions.
- The world-day simulation processes expired contracts and registers those players as free agents, so the free-agent market is populated naturally as careers progress.
- Transfer actions respect the career date and the domain's summer/winter transfer windows; the screen shows the next window when the market is closed.
- Eligible U15 players can be promoted into U19 and eligible U19 players into the first team; promotion buttons disable when age rules or squad capacity prevent the move, and first-team promotions recalculate the wage total.
- Player statistics include world-wide career leaderboards for goals, assists, appearances, goalkeeper saves and clean sheets, shots, key passes, tackles and average match rating; rankings retain retired players and explain empty datasets.
- An `ITactiqonUiDataSource` contract connecting the active career to presentation screens.
- The career match hub simulates every other fixture in the selected world round, then runs the managed club's match through the authoritative minute-by-minute live controller.
- Live match playback supports 1x/2x/3x speed, five-minute advances, a half-time break, live score/statistics, an embedded 2D tactical pitch, event timeline, two in-match tactical presets, interactive substitutions and individual player instructions.
- The managed fixture is committed to its league table and club histories only after full-time; it is not simulated a second time.
- Match management controls operate on the active live simulation: substitutions use currently active players and unused bench players, while individual roles and focus update the live pitch and event timeline. Pitch positioning is based on each player's assigned role and applies attacking, defensive, pressing and roaming focus shifts.
- The live squad panel lists every managed match player as active, unused substitute, pending incoming/outgoing substitution or already substituted, with OVR, pre-match fitness, minutes played and provisional live rating. Pending changes include a direct outgoing/incoming OVR and fitness comparison.
- Settings persist the optional animated match pitch and the preferred default camera mode; the pitch is disabled by default to protect mobile performance.
- Full-time now presents a post-match debrief with player of the match, top performers, team statistics and key events.
- Automatic live playback can be started and paused; the score, clock, 2D pitch markers, event timeline, live shots, shots on target, possession, passing accuracy and recent momentum update while the match runs, with an automatic stop at half-time and full-time.
- The match hub now displays the animated camera-driven pitch through a runtime render texture, with full-pitch, ball-follow and tactical camera modes. The pitch camera is disabled outside the active match hub to avoid unnecessary rendering. Recent goals, shots, saves, corners, key passes and tackles trigger short event-specific ball highlights.
- The club/commercial dashboard is career-backed: ticket prices can be adjusted, stadium capacity expanded and stadium maintenance purchased; supporter sentiment, sponsor contracts and actual matchday income are displayed. These actions use the in-game date and trigger career autosave.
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

## Remaining delivery work
The management screens are connected to the active career and save workflow, but their visual design is still a functional development UI rather than the final production presentation. The match hub uses a runtime-generated, interpolated 2D tactical pitch and a live HUD with event commentary, timeline, statistics, camera modes and event-specific highlights. It is not yet a dedicated broadcast-style 3D match scene, and commentary is text tied to match events rather than voice/broadcast production. Pitch markers and event highlights visualize the authoritative live match state but do not determine simulation outcomes. Settings now persist the animated match-pitch visibility and default camera mode; the pitch remains off by default to protect mobile performance. Unity import, startup-scene/build configuration, Android tooling and end-to-end device playtesting still require local verification.
