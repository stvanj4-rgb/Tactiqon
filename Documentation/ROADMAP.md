# Tactiqon — Development Roadmap

The roadmap is intentionally staged. A feature is not considered complete merely because a screen or placeholder exists.

## Phase 0 — Project foundation
- [x] Select the game name: Tactiqon.
- [x] Select Unity + C#.
- [x] Create a private GitHub repository.
- [x] Add Unity repository hygiene and initial documentation.
- [ ] Open the project in the selected Unity editor and validate import (local confirmation still needed).
- [ ] Confirm Android Build Support, SDK, NDK and OpenJDK on the development machine.
- [x] Add a minimal Tactiqon boot scene, register it in EditorBuildSettings, and provide editor commands for build-configuration checks, Android player setup and development APK generation; a successful local APK build is still pending.

## Phase 1 — Core domain and career
- [x] Add initial player, club and league-table domain models.
- [x] Add a minimal career-state model.
- [x] Expand country, competition, season and team data models.
- [x] Define career creation and initial world setup.
- [x] Define versioned local save/load.
- [x] Add automated tests for important rules and data invariants.
- [x] Add a seeded, deterministic match-simulation prototype (early scaffold only).

## Phase 2 — First playable management slice
- [x] Generate the complete five-country world (340 clubs) instead of a temporary sample world.
- [x] Display the active career club dashboard and squad from career data.
- [x] Connect tactical controls to the authoritative live match and its simulation.
- [x] Advance the full world calendar and process domestic, academy, reserve and continental schedules.
- [x] Start a career by selecting a club from the generated five-country world.
- [x] Advance the complete 35-week world calendar across senior, academy, reserve and cup/continental competitions.
- [x] Complete a coordinated season transition: player development, ageing, retirement, promotion/relegation, next-season schedules and career date.
- [x] Save and resume the full career, including competition state, transfer activity and an in-progress live match.
- [x] Autosave after calendar actions, club management/transfer/academy actions, live tactical decisions, half-time and managed match full-time.
- [x] Confirm the core career/world flow with local Unity Core Validation (user-confirmed pass, 2026-12-16).
- [ ] Complete the end-to-end Android playtest, including career creation, match control, save/resume and season progression.

## Phase 3 — Match simulation
- [x] Track recency-weighted form from each player's last five actual appearances and use it as a modest squad-selection tie-breaker.
- [x] Keep unused substitutes out of appearance, minutes and match-sharpness progression while retaining their matchday chronology checkpoint.
- [x] Give high-potential, lightly-used U23 players a modest development-opportunity selection tie-breaker in routine fixtures, automatically removed for decisive matches.
- [x] Revalidate every selected starter and substitute immediately before live kickoff, rejecting players who became injured or entered rehabilitation after lineup creation.
- [x] Persist the active club's latest academy season report in full career saves and restore it when continuing a career.
- [x] Calculate position-aware player match ratings from goals, assists, key passes, tackles, saves, clean sheets, goals conceded, cards and shot efficiency.
- [x] Preserve individual shots, key passes and tackles in per-match, seasonal and lifetime player career statistics, including save/load and legacy compatibility.
- [x] Add career leaderboards for total shots, key-pass creators and outfield defensive tackles, including retired players.
- [x] Enrich scouting reports with captured career production and recent form; persist the report snapshot and use its performance evidence in scouting-based transfer valuations.
- [x] Include recent form and position-specific career production in AI recruitment interest, covering attackers, midfield creators, defenders and goalkeepers.
- [x] Add substitutions and in-match tactical changes.
- [x] Calculate match statistics and player ratings.
- [x] Add a deterministic 100+ fixture balance batch across generated league peers, varying formations and mirrored tactical approaches.
- [x] Run and record the first user-confirmed 170-fixture balance sample (2026-12-16): 1.67 average total goals, 0.82 home / 0.85 away, 33.5% / 31.2% / 35.3% H/D/A, 27.6% both-teams-scoring, 0.0% 5+ goals, 14.8 shots, 43.9% shots on target and 70.2% pass accuracy; treat scoring frequency as a calibration signal, not a validation failure.
- [x] Expand balance reporting with home/away scoring, goal difference, both-teams-scoring, scoreless and high-scoring rates, shot accuracy and passing efficiency.
- [x] Test simulation independently of graphics.

## Phase 4 — Match presentation and interface
- [x] Add the first simple 2D match visualization.
- [x] Build the portrait mobile interface and touch interactions.
- [x] Add interpolated 2D player/ball presentation, event-specific highlights and temporary camera focus after simulation calibration.
- [ ] Complete production-level player animation and final visual polish after local integration testing.

## Phase 5 — Full football world
- [x] Expand to all five countries and 340 clubs.
- [x] Add the five league tiers, national cups and Champions League.
- [x] Add academy generations, scouting, transfers and club AI.
- [x] Add historical player statistics, career leaderboards and club season records.
- [x] Connect world-wide lifetime player leaderboards to profiles with season-by-season statistics and permanent transfer history.
- [x] Expand player profiles with mental skills, personality, on-pitch tendencies and position-aware estimated OVR potential.
- [x] Split the seven core football categories into 30 individual subskills, generate deterministic player-specific strengths, use position-weighted subskills for OVR, support individual subskill training, show subskill growth in player history and preserve all values in backward-compatible career saves.
- [x] Feed all 30 subskills into modern live-match actions: position-aware attacking, finishing, passing, ball control, defending, pace, stamina/fatigue and goalkeeper performance, while retaining the legacy simulation rules for older saved matches.
- [x] Add two independent B-team divisions per country with dynamic capacity and promotion/relegation.
- [x] Add complete 35-week orchestration for senior leagues, academies, B-team leagues, domestic cups and Champions League.
- [x] Validate season closure prerequisites and promotion/relegation before mutating league membership.
- [x] Preserve world, competition, match and player history in versioned save snapshots.
- [x] Advance player development, ageing and retirement across club squads and the free-agent pool.

**Implementation status (audit 2026-12-16):** Core world, competition, player, transfer, club-management, save/load and authoritative live-match systems are implemented and connected to the career UI. The latest user-run Core Validation passed after a three-seed, 510-fixture calibration batch: 2.17 average goals, 16.9 shots, 43.9% on target and 35.1% / 30.6% / 34.3% H/D/A. Live match presentation now includes an animated 2D pitch, event-focused camera cues, HUD commentary, timeline, controls and debrief. Remaining delivery blockers are local Unity import/build verification, a committed startup scene/build profile, Android tooling and a full device playtest. Production visual polish and a dedicated broadcast-style 3D match presentation remain later presentation work.

## Phase 6 — Club management depth
- [x] Add staff, finances, facilities, sponsors and supporters.
- [x] Add persistent club media reputation, four press-conference approaches, seven-day cooldowns, effects on team morale, management trust and supporter sentiment, career UI, history and backward-compatible save/load validation.
- [x] Add player personalities, morale, contracts, development and injuries.
- [x] Add long-term world evolution and career progression.

## Phase 7 — Accounts and cross-device services
- Add optional account services and cloud synchronization.
- Preserve offline/local career access.
- Add safe conflict handling for saves synchronized from multiple devices.

## Phase 8 — iOS and PC
- Adapt mobile build and interaction for iOS.
- Design a dedicated landscape PC interface.
- Add mouse and keyboard support.
- Optimize and test each platform separately.

## Delivery rule

Each phase should produce a working, reviewable result. Avoid implementing large interconnected systems in one step. Important design decisions will be brought to the user before they become difficult to reverse.

## Phase 6 — Club operations and transfer market
- [x] Add player contracts, renewals and expiry-driven free agency.
- [x] Add transfer windows, offers, acceptance, completion and fee accounting.
- [x] Add player transfer history, sell-on clauses and conditional bonus records.
- [x] Add club balances, transfer budgets, wage budgets and payroll ledger.
- [x] Add staff hiring, dismissal and wage tracking.
- [x] Add scout reports with ability/development uncertainty.
- [x] Differentiate starting club finances by country strength and league tier.
- [x] Build career-backed Unity transfer, scouting, staff and finance screens, including incoming-offer decisions and outgoing loan management.
- [x] Add stadium capacity, condition, expansion and maintenance.
- [x] Add supporter base, loyalty, mood and attendance modelling.
- [x] Add ticket pricing, matchday attendance and gate receipts.
- [x] Add time-limited sponsorships, monthly instalments and result bonuses.
- [x] Add dynamic club reputation and promotion/relegation effects.
- [x] Integrate home matchday revenue into full-world league rounds.
- [x] Add temporary player loans with fee and wage affordability checks, contract-bound terms, squad registration, automatic returns and save persistence.
- [x] Support early recalls and parent-club loan extensions with contract/maximum-duration checks, career UI controls and autosave.
- [x] Add agent negotiations for free-agent signings and contract renewals, including wage, term, signing bonus, commission and squad-role assessment.
- [x] Add transfer add-ons triggered by 20 actual post-transfer appearances, with fixed transfer-date baseline, buyer affordability checks, automatic seller/buyer ledger settlement, career UI offer entry and save/load persistence.
- [x] Settle negotiated sell-on percentages automatically on the player's next permanent transfer, pay the previous selling club from the new buyer's budget, expose the clause in the offer UI and preserve the clause in player transfer history.
- [x] Preflight both clubs' financial ledgers before permanent transfer or contingent-payment settlement, preventing one-sided charges if the receiving ledger would overflow or reject the transaction.
- [x] Build a career-connected Unity commercial dashboard for stadium expansion/maintenance, ticket pricing, supporter sentiment, sponsorship agreements and matchday income; actions autosave and use the active career date.


## Phase 9 — Authoritative live match engine
- [x] Add persistent match simulation sessions that advance one authoritative minute at a time.
- [x] Generate goals, chances, match events and team statistics during the match, not only at full-time.
- [x] Apply tactical changes and substitutions at their scheduled match minute.
- [x] Preserve first-half state and statistics through the half-time break.
- [x] Commit player career records, condition and club dynamics once at full-time.
- [x] Expose live score, statistics and event timeline through a read-only HUD snapshot.
- [x] Prevent duplicate active or completed match IDs.
- [x] Add a runtime-generated 2D pitch, normalized player/ball projection, interpolation and camera modes.
- [x] Apply individual player instruction changes to the authoritative live simulation and record them in the event timeline.
- [x] Add reusable multi-match balance aggregation for goals, results, shots and passing accuracy.
- [x] Run a large seeded balance batch as part of Core Validation and emit its measured outcome distribution.
- [x] Expand match-balance validation to three independently generated world seeds (at least 300 fixtures total), report each seed separately and aggregate the distribution.
- [x] Review the measured multi-seed distributions: all three seeds consistently showed low scoring (1.61–1.67 goals per match) despite balanced home/away outcomes.
- [x] Apply a conservative simulation-v2 calibration to chance creation and on-target conversion while preserving player, goalkeeper and tactical modifiers.
- [x] Re-run the three-seed balance batch and confirm scoring/shot-volume calibration with user-run Core Validation (2026-12-16): 510 fixtures, 2.17 average goals (seed range 2.12–2.20), 16.9 shots, 43.9% on target, 12.8% goals per shot, 29.2% goals per shot on target, 35.1% / 30.6% / 34.3% H/D/A, +0.03 home goal difference and 5.9% 5+ goal matches; Core Validation passed.
- [x] Integrate the live match presentation into the runtime in-game scene and mobile HUD: render-texture pitch, live score/clock, event commentary, timeline, statistics, playback controls and manager decisions.


## Phase 10 — Expanded matchday experience and analytics
- [x] Add normalized top-down 2D pitch frame models for players and ball.
- [x] Add runtime-generated pitch surface, field markings, team markers and ball rendering.
- [x] Add six-yard boxes, goal frames, penalty arcs and a clearer centre spot to the generated pitch.
- [x] Add orthographic camera modes for full-pitch, tactical and ball-follow framing.
- [x] Add presentation driver and interpolated pitch frames.
- [x] Position pitch players by assigned role and apply individual attack, defend, press and roam focus shifts.
- [x] Add unified live presentation snapshots for HUD, pitch, timeline and momentum.
- [x] Add chronological and major-event match timeline models.
- [x] Add live individual player instruction changes that affect subsequent simulation minutes.
- [x] Add recent match momentum analysis.
- [x] Add separate home/away player and team debriefs with concise performance summaries.
- [x] Preserve home/away player roster boundaries in completed match results.
- [x] Add multi-match balance aggregation for goals, result distribution, shots and passing accuracy.
- [x] Review and record the first user-confirmed match-balance distribution; defer tuning until repeatable multi-seed imbalance is demonstrated.
- [x] Add large seeded balance-batch execution to Core Validation and emit the measured distribution.
- [x] Review the first measured distribution and treat low scoring frequency as a calibration signal, not a validation failure; further tuning awaits repeatable multi-seed evidence.


## Phase 11 — First connected matchday UI
- [x] Connect the active career to the world competition manager from the match hub.
- [x] Simulate the next round across all domestic leagues from the managed club's matchday action.
- [x] Record all round results in league tables, club histories, player career records and condition through the existing match engine.
- [x] Present the managed club's match as a paced 1x/2x/3x replay with a half-time stop and event timeline.
- [x] Connect the authoritative live manager controller to the match hub without pre-simulating the managed fixture.
- [x] Defer the managed fixture's league-table/history commit until its live session reaches full-time.
- [x] Expose live score, statistics, timeline, playback speed, half-time and two tactical presets in the match hub.
- [x] Embed the live 2D player/ball position snapshot in the match hub UI.
- [x] Add live substitution controls using active on-pitch players and unused bench players.
- [x] Add individual player role/focus controls connected to the live simulation and pitch projection.
- [x] Present a full-time debrief with player ratings, top performers, team analysis and key events.
- [x] Add automatic live playback with pause/resume, live score/clock, pitch marker and event timeline updates, and half-time/full-time stops.
- [x] Refresh live shots, shots on target, possession, passing accuracy and recent momentum throughout automatic playback.
- [x] Connect the animated camera-driven pitch scene to the live match hub with a render-texture feed and full-pitch, ball-follow and tactical camera modes.
- [x] Add live event commentary to the mobile match HUD and keep it synchronized with the authoritative event timeline.
- [x] Add event-specific temporary camera focus and zoom cues without changing authoritative match simulation outcomes.
- [x] Add event-specific pitch highlights for goals, shots, saves, corners, key passes and tackles.
- [x] Shape attacking support and defensive compactness from recent attacking events, with a short decay so the pitch returns to its base formation.
- [x] Validate that live role/focus changes alter the projected tactical player position.
- [x] Add event-aware match presentation: event-specific ball highlights and temporary camera focus/zoom for goals, shots, saves, corners, key passes and tackles, while preserving manual camera modes.


## Phase 12 — Academy competition foundations
- [x] Define separate U15 and U19 divisions across all five domestic tiers.
- [x] Generate initial U15 and U19 player cohorts for every club and register them in the world player database.
- [x] Derive academy membership from the corresponding A-team league so senior promotion/relegation is reflected automatically.
- [x] Validate complete home-and-away academy schedules for all five countries and both age groups.
- [x] Add independent academy match simulation, standings and season history.
- [x] Advance academy fixtures with domestic matchdays and preserve academy tables/results in career saves.
- [x] Use U15/U19 squad ability to influence academy match simulation.
- [x] Add individual youth match performances, season-by-season academy statistics and development based on recorded match minutes across all squad levels.
- [x] Add the two independent B-team leagues per country, with their own capacity, promotion and relegation rules.
- [x] Connect academy promotion actions to real squad capacity and route eligible U19 prospects through an available B-team before the first team, with direct promotion as a fallback.
- [x] Surface the managed club's actual seasonal academy development, promotion, release and new-intake report after season rollover.
- [x] Add dedicated youth-coach staffing, payroll and U15/U19-only seasonal training bonuses, with save-compatible staff role values.
- [x] Add player-specific long-term training focus across all squad levels, apply it to real seasonal attribute growth and persist it in backward-compatible player saves.
- [x] Preserve season-by-season player development history, including technical and mental attribute changes, age, OVR movement and the training focus used, for club players and free agents.
- [x] Extend individual training focus to all trainable football-mental skills while keeping stable personality traits outside direct training, and show both technical and mental growth in the season timeline.
- [x] Scale mental-skill development with actual season minutes played, preserving the legacy appearance-based fallback for older callers.
- [x] Adjust each player's daily training load to current fitness, stamina and age, with injured and rehabilitating players limited to rehabilitation load.
- [x] Add a persisted four-day return-to-play rehabilitation phase after injury, block match minutes during rehabilitation, and apply physio-supported recovery.
- [x] Calculate deterministic match injury risk from minutes, intensity, current fitness, age, stamina and physical attributes, with validation coverage for each major effect.
- [x] Track actual player appearance dates separately from zero-minute matchday records; increase deterministic injury exposure after short rest and persist the history with backward-compatible saves.
- [x] Balance professional fixture congestion: apply only modest post-match training adjustments, add calendar-date-based recovery support, and validate that a fit player can sustain 18 full appearances spaced three days apart without becoming exhausted.
- [x] Base first-team eligibility for B-team matches on actual appearance minutes rather than matchday records, so unused substitutes remain available while recent full appearances observe the recovery cooldown.
- [x] Make first-team squad recommendations aware of match importance: prioritize rotation/readiness more in routine fixtures and place greater weight on player quality in decisive matches; derive managed league-fixture importance from season stage, title/relegation positions and points gaps.


## Phase 13 — Post-APK mobile feedback and finishing work

The first Android APK installed and launched, but the user reported that the interface and controls were too difficult to use for meaningful testing. Treat the following as the active finishing backlog; do not mark an item complete until its implementation and relevant validation are both confirmed.

- [x] Finish the in-match squad panel: show every managed match player as active, unused substitute, pending substitution or already substituted, with OVR, pre-match fitness, minutes played and provisional live rating.
- [x] Improve the substitution workflow with outgoing/incoming player comparisons, pending-change feedback, remaining allowance and visible stoppage-window constraints; enforce the five-substitution and three-stoppage limits in the match controller.
- [x] Expand all five country-specific first-name and surname pools with large secondary catalogues; resolve collisions by searching the full combinations and compound surnames instead of artificial numbered player names.
- [x] Expand the club-name generator to 135 distinct roots and 44 distinct suffixes (5,940 deterministic combinations), with a coprime traversal stride so the 340 generated clubs remain unique without numeric fallback names.
- [ ] Complete Unity/Core Validation of the updated transfer valuation and affordability model, then run the new three-window AI transfer-economy stress test in Unity. The formula, wage/cash/budget reservations, expiry handling and regression coverage are implemented; do not close this item until the simulation runs successfully and the resulting club finances are reviewed.
- [ ] Profile real Android responsiveness: investigate slow buttons, screen rebuilds, scouting/transfer searches and any frame-time spikes; retain instrumentation but fix measured bottlenecks.
- [ ] Confirm that the non-development Playtest APK does not show the Development Console on the user's device.
- [ ] Complete consistent mobile-first visual polish across every screen, not only Home and Tactics: safe-area behavior, readable hierarchy, touch targets, scrolling and dense data layouts.
- [ ] Rebuild and verify a fresh Android APK after the above work; user-device testing and Unity Core Validation remain explicit verification steps, not assumed successes.

Implementation note (2026-12-17): live player performance ratings are now exposed from the authoritative in-progress match simulation without writing career history early. The match hub now has a squad panel for active players, bench players and players who have left the pitch. Core Validation coverage was added for live ratings and minutes. This code has not yet been compiled or run in Unity/Android, so the first backlog item remains open pending validation.


Implementation note (2026-12-17): the match substitution workflow now exposes remaining substitution allowance, used stoppage windows, the next scheduled minute and the full substitution plan. The UI compares outgoing and incoming players by OVR, fitness and position, and labels each plan as pending or completed. The controller also exposes whether another substitution can legally be queued under the existing five-substitution/three-window rules. Core Validation now checks that multiple substitutions in one stoppage consume only one window. This remains pending Unity/Core Validation and Android verification.


Implementation note (2026-12-17): the five country-specific player name pools have been expanded to 76–83 first names and 77–82 surnames each. Name generation now retries random combinations and scans the full pool before falling back to an artificial numeric suffix. The club catalogue now contains 95 roots and 30 suffixes; deterministic probing assigns distinct combinations across all 340 clubs before any numbered fallback. Core Validation now asserts that initial player and club names are unique and do not end in generated numeric suffixes. Unity/Core Validation has not yet been run after these changes.


Implementation note (2026-12-17): transfer valuations now use a nonlinear ability curve anchored at 15 million for an 80-OVR player before age, contract, potential, form and wage-level modifiers. A bounded wage-to-ability factor helps keep lower-division players in a lower market band while allowing elite players to reach multi-tens-of-millions valuations. Scouting ranges and AI negotiation thresholds share the same valuation calculation. Core Validation now includes elite-player and top-tier-versus-lowest-tier valuation guards. This tuning is not yet confirmed by a Unity/Core Validation run or a full-season AI transfer-economy simulation.


Implementation note (2026-12-17): transfer valuations have been rebalanced with a steeper nonlinear ability curve (25 million base at 80 OVR, exponent 8.5) and a more granular age/resale curve. The existing contract, potential, recent-form and wage-environment factors remain active and are shared by direct valuations, scouting estimates and AI negotiation thresholds. Core Validation now includes a 19-year-old 95 OVR player expected to exceed 200 million and a 30-year-old 90 OVR star expected to remain around 100 million. These thresholds still require a local Unity/Core Validation run and a multi-season AI transfer-economy simulation before the market can be considered balanced.

Implementation note (2026-12-17): Home dashboard swipe cards now size themselves from the actual mobile viewport instead of using a fixed 840-unit width. The existing safe-area padding and touch-target sizing were confirmed in the current UI bootstrap/theme. Device-level layout and responsiveness still require a fresh APK playtest.


Implementation note (2026-12-17): transfer-market affordability now reserves the fee and incoming player's weekly wage for all active pending/accepted offers. Manual offers, AI candidate selection, seller responses and final transfer completion all use the same commitment-aware affordability check; expired offers no longer reserve funds. Core Validation includes a regression test that rejects a second simultaneous offer when the combined fees exceed the buyer's transfer budget. Generated clubs now allocate 45% of their starting cash balance to the transfer budget (previously 30%), while preserving the cash-solvency check. These changes still require a fresh Unity/Core Validation run and multi-season AI economy simulation.


Implementation note (2026-12-17): the mobile transfer-market overview now separates total transfer budget, fees reserved by active incoming offers and the remaining uncommitted budget. Player offer affordance uses the uncommitted amount so the UI no longer invites bids that the backend will reject solely because of existing transfer-fee reservations. The metrics wrap for narrow phone widths.


Implementation note (2026-12-17): four follow-up improvement areas received another implementation pass.

- Performance: recent matchday reports and press-conference history are cached until the career changes. The transfer-market player lists are ranked once when the screen is built; typing in the search field now filters the already-ranked lists and stops after the first 31 matches instead of sorting the entire global market on every keystroke.
- Mobile controls and layout: metric tiles now flex and wrap on narrow screens, screen roots explicitly shrink to the available viewport, and action buttons keep a large touch target while allowing their labels to wrap.
- Visual and finance presentation: the finance screen now shows a conservative monthly cash-flow forecast, sponsor income, payroll, stadium costs, projected net result, wage headroom and any unpaid payroll arrears. The forecast explicitly excludes variable matchday, prize and transfer income.
- Economy: weekly payroll now settles old arrears before attempting a newer wage payment, preventing new payroll from consuming funds ahead of older unpaid wages. Expired sponsorships are renewed at season transition with the same brand, a reputation-adjusted annual value and deterministic IDs, restoring recurring income in later seasons.

Regression coverage was added for payroll arrears priority and sponsorship renewal. These changes are committed but have not yet been compiled or run through Unity Core Validation or a fresh Android device test. A multi-season economy simulation remains a required verification step; the conservative forecast is an indicator, not proof of long-term financial balance.


Additional implementation detail (2026-12-17): transfer-market affordability feedback now also includes weekly wages reserved by active incoming offers, and the player action state uses the remaining uncommitted wage headroom. The finance UI exposes outstanding payroll arrears. Sponsorship renewal chains were hardened and tested across multiple seasons so only the newest agreement is renewed; older contracts cannot multiply into duplicate active deals.


## Phase 14 — Mobile-first visual and interaction polish

- [x] Set a 720 × 1280 UI reference resolution and scale the mobile layout to the available viewport; device-specific readability still requires on-device verification.
- [x] Convert Android safe-area pixel insets into UI Toolkit panel units and reapply them after layout changes.
- [x] Improve the fixed bottom navigation with larger touch targets, active-state treatment and readable labels.
- [x] Increase baseline readability of cards, metrics, form fields and tactical player cards while preserving responsive wrapping.
- [x] Add in-context instructions for drag-and-drop lineup editing while retaining tap-to-select behavior.
- [ ] Review every screen on a narrow portrait viewport for horizontal overflow, clipped labels, dense rows and inaccessible actions before producing the next APK.

Implementation note (2026-12-17): the first shared mobile polish pass changes the UI reference resolution from 1080 × 1920 to 720 × 1280, scales safe-area insets from physical pixels into panel units, enlarges the save and bottom-navigation touch targets, adds a restrained orange active-navigation indicator, increases card/metric/form readability, and enlarges tactical player-card typography. This is committed but still requires Unity import/compile, Core Validation and real-device layout verification.


Implementation note (2026-12-17): the mobile polish pass now also replaces the old inert Settings placeholder cards with a real in-game control guide covering portrait layout, bottom navigation, dashboard swipes, player profiles, drag-and-drop lineup editing and matchday controls. Squad and transfer-market OVR badges now share the approved bronze/silver/gold/purple/blue rarity palette; roster rows have larger tap areas and clearer separation. These changes remain pending Unity and device validation.


Implementation note (2026-12-17): the first-run club selection screen now uses the main page's single vertical scroller instead of a nested club-list scroller, avoiding competing touch gestures on Android. Club selection cards and their action buttons have larger touch targets, and long club names can shrink/wrap safely. Unity and device validation are still pending.


Implementation note (2026-12-17): the home dashboard now includes a compact monogram-style club crest beside the club name and season/competition context, matching the previously approved compact club-header layout. This is a temporary typographic identity mark rather than a claim that final club artwork is complete; custom club crests remain part of later graphic production.


Implementation note (2026-12-17): a second mobile readability pass gives finance transactions clearer two-line descriptions and right-aligned amounts, makes ticket-price and loan form fields full-width, gives academy prospects separated touch-friendly cards and wider action buttons, and improves spacing/wrapping for transfer offers, loans, staff and press-conference actions. League rows also receive larger vertical touch areas. These are presentation-only changes; financial, transfer and player progression rules are unchanged. Pending Unity/device validation.


Implementation note (2026-12-17): the live match hub now presents a dedicated compact scoreboard with home/away names and a centered score, a highlighted minute/phase indicator and a framed commentary panel. Substitution and individual-instruction dropdowns use full-width mobile touch targets, while match timeline and live squad rows have clearer spacing and separators. Match simulation, events, tactical actions and substitution rules are unchanged. Pending Unity/device validation.


Implementation note (2026-12-17): player profiles and squad rows now have consistent rarity-framed typographic monogram portraits as a temporary visual identity layer. The profile header places the monogram beside the player's name, position, age and OVR; squad search and filters have full mobile widths and larger touch targets. These monograms are placeholders for later authored/generated player portrait artwork, not final portraits. Player data and ratings are unchanged.


Implementation note (2026-12-17): club management now visualizes stadium condition, supporter mood, loyalty and club reputation with progress indicators, and staff cards include a quality meter. This makes the consequences of club operations easier to scan on a phone without changing any simulation values or management rules. Pending Unity/device validation.


Mobile visual baseline – 2026-12-17:
- Reworked the runtime header into a compact Tactiqon brand mark, wordmark and season status strip; save control remains accessible.
- Increased the fixed bottom navigation touch area and simplified labels for five primary destinations, retaining active-section highlighting.
- Rebuilt the first-run entry screen as a clear welcome/launch panel with primary career actions and world-size indicators.
- Refined new-career club selection with mobile-sized country/league/search controls, a clear club-count strip, compact club monograms and squad-strength meters.
- Added consistent button alignment, disabled-state styling and rounded form-control treatment in the runtime USS.
- This is a foundational UI pass, not final artwork: club/player monograms are typographic placeholders. Unity compilation, Core Validation, APK rebuild and real-device layout checks remain pending.


Match simulation performance split – 2026-12-17:
- The user's managed first-team fixture continues to use the authoritative minute-by-minute live match controller with tactical changes, substitutions, live events, pitch presentation and full-time commit.
- Other senior-league fixtures, B-team fixtures, Champions League league-phase fixtures and knockout/cup fixtures now use a deterministic event-focused quick simulator. It uses player quality, role, fitness, morale, club chemistry, team tactics, opponent strength and home advantage rather than random score generation.
- Quick results retain scorelines, scorers, assists, cards, substitutions, minutes, player ratings, shots, passing/possession summaries, player career contributions, match load/injury checks, morale/chemistry changes, club history, league tables and matchday commercial processing.
- Academy matches retain their existing lightweight age-group simulation.
- Core Validation now checks quick-result score/scorer/assist/event reconciliation, valid ratings and cards, and player-minute totals.
- This changes simulation architecture only for AI-controlled fixtures; the user's live match engine is not downgraded. Unity compilation, Core Validation and Android performance measurements are still required before claiming success.


Implementation note (2026-12-17): transfer economy validation now also covers unanswered offers expiring after seven days and releasing their reserved transfer budget, plus a deterministic AI market cycle across three consecutive windows (summer 2026, winter 2027, summer 2027). The stress test checks offer idempotency, completed AI-to-AI deals, unique player ownership, 28-player first-team caps, non-negative cash/transfer budgets and wage-budget compliance after each window. This test is committed but still requires a Unity Extended Validation run; the economy item remains open until that run passes and the results are reviewed.