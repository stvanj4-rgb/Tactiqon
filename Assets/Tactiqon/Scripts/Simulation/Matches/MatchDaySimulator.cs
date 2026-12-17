using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;
using Tactiqon.Simulation.Players;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>
    /// Full deterministic matchday simulation. Produces events and individual performances,
    /// applies player load, and writes career statistics exactly once.
    /// </summary>
    public sealed class MatchDaySimulator
    {
        private readonly HashSet<string> _completedMatchIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _activeMatchIds = new HashSet<string>(StringComparer.Ordinal);

        public LiveSession BeginLiveSession(Club homeClub, Club awayClub,
            MatchLineup homeLineup, MatchLineup awayLineup, MatchTactics homeTactics,
            MatchTactics awayTactics, MatchDaySettings settings)
        {
            if (homeClub == null || awayClub == null) throw new ArgumentNullException("Both clubs are required.");
            if (homeClub.Id == awayClub.Id) throw new ArgumentException("A club cannot play against itself.");
            if (homeLineup == null || awayLineup == null || homeTactics == null ||
                awayTactics == null || settings == null)
                throw new ArgumentNullException("Lineups, tactics and match settings are required.");
            string matchId = settings.MatchId ?? homeClub.Id + "_" + awayClub.Id + "_" +
                settings.SeasonNumber + "_" + settings.MatchDate.ToString("yyyyMMdd") + "_" + settings.Seed;
            if (_completedMatchIds.Contains(matchId) || !_activeMatchIds.Add(matchId))
                throw new InvalidOperationException("This match is already active or has been simulated by this simulator instance.");
            return new LiveSession(this, homeClub, awayClub, homeLineup, awayLineup,
                homeTactics, awayTactics, settings, matchId);
        }

        /// <summary>
        /// Stateful authoritative simulation. Each call to AdvanceOneMinute performs and
        /// commits exactly one minute of football; manager decisions affect later minutes.
        /// Career records and player condition are committed once, at full-time.
        /// </summary>
        public sealed class LiveSession
        {
            private readonly MatchDaySimulator _owner;
            private readonly TeamRuntime _home;
            private readonly TeamRuntime _away;
            private readonly MatchDaySettings _settings;
            private readonly string _matchId;
            private readonly Random _random;
            private readonly List<MatchEvent> _events = new List<MatchEvent>();
            private readonly List<MatchSubstitutionRecord> _substitutions = new List<MatchSubstitutionRecord>();
            private readonly List<MatchTacticalChange> _homeTactics = new List<MatchTacticalChange>();
            private readonly List<MatchTacticalChange> _awayTactics = new List<MatchTacticalChange>();
            private readonly List<PlannedSubstitution> _homeSubs = new List<PlannedSubstitution>();
            private readonly List<PlannedSubstitution> _awaySubs = new List<PlannedSubstitution>();
            private int _homeTacticIndex, _awayTacticIndex;
            private bool _finalized;
            private bool _homeInPossession;
            private int _counterAttackWindow;

            public int CurrentMinute { get; private set; }
            public int HomeGoals => _home.Goals;
            public int AwayGoals => _away.Goals;
            public bool IsComplete => _finalized;
            public MatchDayResult Result { get; private set; }
            public IReadOnlyList<MatchEvent> Events => _events.AsReadOnly();
            public MatchTeamStatistics HomeStatistics => CreateLiveStatistics(_home, _away);
            public MatchTeamStatistics AwayStatistics => CreateLiveStatistics(_away, _home);
            public IReadOnlyList<string> HomeActivePlayerIds => _home.Active.Select(p => p.Id).ToList().AsReadOnly();
            public IReadOnlyList<string> AwayActivePlayerIds => _away.Active.Select(p => p.Id).ToList().AsReadOnly();
            public IReadOnlyList<MatchPlayerInstruction> HomeInstructions => _home.InstructionSnapshot;
            public IReadOnlyList<MatchPlayerInstruction> AwayInstructions => _away.InstructionSnapshot;

            /// <summary>Returns provisional, non-persistent player ratings from the current live match state.</summary>
            public IReadOnlyList<MatchPlayerPerformance> GetLivePerformances(bool homeTeam)
            {
                TeamRuntime team = homeTeam ? _home : _away;
                TeamRuntime opponent = homeTeam ? _away : _home;
                var performances = new List<MatchPlayerPerformance>(team.AllMatchPlayers.Count);
                foreach (Player player in team.AllMatchPlayers)
                {
                    PlayerStats stats = team.GetStats(player);
                    decimal rating = MatchPlayerRatingCalculator.Calculate(player, stats.Minutes,
                        stats.Goals, stats.Assists, stats.YellowCards, stats.RedCards,
                        stats.Shots, stats.KeyPasses, stats.Tackles, stats.Saves,
                        team.Goals, opponent.Goals);
                    performances.Add(new MatchPlayerPerformance(player, stats.Minutes,
                        stats.Goals, stats.Assists, stats.YellowCards, stats.RedCards,
                        stats.Shots, stats.KeyPasses, stats.Tackles, stats.Saves, rating));
                }
                return performances.AsReadOnly();
            }

            internal LiveSession(MatchDaySimulator owner, Club homeClub, Club awayClub,
                MatchLineup homeLineup, MatchLineup awayLineup, MatchTactics homeTactics,
                MatchTactics awayTactics, MatchDaySettings settings, string matchId)
            {
                _owner = owner;
                _home = new TeamRuntime(homeClub, homeLineup, homeTactics, settings.SimulationVersion);
                _away = new TeamRuntime(awayClub, awayLineup, awayTactics, settings.SimulationVersion);
                _settings = settings;
                _matchId = matchId;
                _random = new Random(settings.Seed);
                _homeInPossession = _random.Next(2) == 0;
                _events.Add(new MatchEvent(0, MatchEventType.KickOff, null, "Kick-off"));
                if (settings.SimulationVersion >= 2)
                {
                    TeamRuntime kickoffTeam = _homeInPossession ? _home : _away;
                    _events.Add(new MatchEvent(0, MatchEventType.PossessionChange,
                        kickoffTeam.Club.Id, kickoffTeam.Club.Name + " starts with the ball"));
                }
            }

            public void ScheduleTacticalChange(bool homeTeam, int minute, MatchTactics tactics)
            {
                EnsureRunning();
                if (minute <= CurrentMinute || minute > 90) throw new ArgumentOutOfRangeException(nameof(minute));
                if (tactics == null) throw new ArgumentNullException(nameof(tactics));
                List<MatchTacticalChange> plans = homeTeam ? _homeTactics : _awayTactics;
                if (plans.Any(item => item.Minute == minute))
                    throw new InvalidOperationException("A tactical change is already scheduled for this minute.");
                plans.Add(new MatchTacticalChange(minute, tactics));
                plans.Sort((a, b) => a.Minute.CompareTo(b.Minute));
            }

            public void ScheduleSubstitution(bool homeTeam, int minute, string playerOffId, string playerOnId)
            {
                EnsureRunning();
                if (minute <= CurrentMinute || minute > 90) throw new ArgumentOutOfRangeException(nameof(minute));
                List<PlannedSubstitution> plans = homeTeam ? _homeSubs : _awaySubs;
                TeamRuntime team = homeTeam ? _home : _away;
                if (plans.Count >= 5) throw new InvalidOperationException("Five substitutions have already been scheduled.");
                if (team.FindActive(playerOffId) == null || team.FindBench(playerOnId) == null)
                    throw new InvalidOperationException("Substitution players must be active and on the bench.");
                if (plans.Any(item => item.PlayerOffId == playerOffId || item.PlayerOnId == playerOnId))
                    throw new InvalidOperationException("A player cannot be involved in more than one planned substitution.");
                if (plans.Select(item => item.Minute).Append(minute).Distinct().Count() > 3)
                    throw new InvalidOperationException("Substitutions may use no more than three stoppage windows.");
                plans.Add(new PlannedSubstitution(minute, playerOffId, playerOnId));
                plans.Sort((a, b) => a.Minute.CompareTo(b.Minute));
            }

            public void ChangePlayerInstruction(bool homeTeam, MatchPlayerInstruction instruction)
            {
                EnsureRunning();
                if (instruction == null) throw new ArgumentNullException(nameof(instruction));
                TeamRuntime team = homeTeam ? _home : _away;
                team.ApplyInstruction(instruction);
                _events.Add(new MatchEvent(CurrentMinute, MatchEventType.InstructionChange, team.Club.Id,
                    "Individual instruction changed for " + instruction.PlayerId));
            }

            public void AdvanceOneMinute()
            {
                EnsureRunning();
                if (CurrentMinute >= 90) throw new InvalidOperationException("The match is already at full-time.");
                int minute = ++CurrentMinute;
                ApplyLiveTacticalChanges(_home, _homeTactics, ref _homeTacticIndex, minute);
                ApplyLiveTacticalChanges(_away, _awayTactics, ref _awayTacticIndex, minute);
                ApplyLiveSubstitutions(_home, _homeSubs, minute);
                ApplyLiveSubstitutions(_away, _awaySubs, minute);
                if (minute == 45) _events.Add(new MatchEvent(minute, MatchEventType.HalfTime, null, "Half-time"));
                _home.TickMinute();
                _away.TickMinute();
                TeamRuntime attacking = _homeInPossession ? _home : _away;
                TeamRuntime defending = _homeInPossession ? _away : _home;
                bool counterAttack = _counterAttackWindow > 0;
                bool possessionLost = _settings.SimulationVersion == 1
                    ? SimulateTeamMinuteLegacy(attacking, defending, minute, _random, _events)
                    : SimulateTeamMinute(attacking, defending, minute, _random, _events, counterAttack);
                if (_counterAttackWindow > 0) _counterAttackWindow--;
                if (possessionLost)
                {
                    attacking.ResetPossession();
                    defending.ResetPossession();
                    _homeInPossession = !_homeInPossession;
                    _counterAttackWindow = 2;
                }
                if (minute == 90) FinalizeMatch();
            }

            private void ApplyLiveTacticalChanges(TeamRuntime team, List<MatchTacticalChange> plans,
                ref int index, int minute)
            {
                while (index < plans.Count && plans[index].Minute == minute)
                {
                    team.ApplyTactics(plans[index].Tactics);
                    _events.Add(new MatchEvent(minute, MatchEventType.TacticalChange, team.Club.Id,
                        "Tactical instructions changed"));
                    index++;
                }
            }

            private void ApplyLiveSubstitutions(TeamRuntime team, List<PlannedSubstitution> plans, int minute)
            {
                foreach (PlannedSubstitution plan in plans.Where(item => item.Minute == minute).ToList())
                {
                    Player outgoing = team.FindActive(plan.PlayerOffId);
                    Player incoming = team.FindBench(plan.PlayerOnId);
                    if (outgoing == null || incoming == null) continue;
                    team.Substitute(outgoing, incoming);
                    _substitutions.Add(new MatchSubstitutionRecord(minute, outgoing.Id, incoming.Id));
                    _events.Add(new MatchEvent(minute, MatchEventType.Substitution, team.Club.Id,
                        incoming.FullName + " replaces " + outgoing.FullName));
                }
            }

            private void FinalizeMatch()
            {
                if (_finalized) throw new InvalidOperationException("Match finalization can only happen once.");
                _events.Add(new MatchEvent(90, MatchEventType.FullTime, null, "Full-time"));
                int totalPossession = _home.PossessionWeight + _away.PossessionWeight;
                int homePossession = totalPossession == 0 ? 50 :
                    Clamp((int)Math.Round(100.0 * _home.PossessionWeight / totalPossession), 20, 80);
                var performances = new List<MatchPlayerPerformance>();
                RecordPerformances(_home, _away, _settings, performances);
                RecordPerformances(_away, _home, _settings, performances);
                MatchTeamStatistics homeStats = _home.CreateStatistics(homePossession);
                MatchTeamStatistics awayStats = _away.CreateStatistics(100 - homePossession);
                _home.Club.Dynamics.RecordSharedMatch(_home.AllMatchPlayers);
                _away.Club.Dynamics.RecordSharedMatch(_away.AllMatchPlayers);
                _home.Club.Dynamics.RecordMatchResult(_home.Goals, _away.Goals, _home.AllMatchPlayers);
                _away.Club.Dynamics.RecordMatchResult(_away.Goals, _home.Goals, _away.AllMatchPlayers);
                _home.Club.Dynamics.RecalculateChemistry(_home.Club.Squads.GetAllPlayers());
                _away.Club.Dynamics.RecalculateChemistry(_away.Club.Squads.GetAllPlayers());
                Result = new MatchDayResult(_home.Club.Id, _away.Club.Id, _home.Goals, _away.Goals,
                    homeStats, awayStats, _events, performances, _substitutions, _home.AllMatchPlayers.Count);
                _owner._activeMatchIds.Remove(_matchId);
                _owner._completedMatchIds.Add(_matchId);
                _finalized = true;
            }

            private static MatchTeamStatistics CreateLiveStatistics(TeamRuntime team, TeamRuntime opponent)
            {
                int total = team.PossessionWeight + opponent.PossessionWeight;
                int possession = total == 0 ? 50 :
                    Clamp((int)Math.Round(100.0 * team.PossessionWeight / total), 20, 80);
                return team.CreateStatistics(possession);
            }

            private void EnsureRunning()
            {
                if (_finalized) throw new InvalidOperationException("The match is complete.");
            }
        }

        public MatchDayResult Simulate(Club homeClub, Club awayClub, MatchLineup homeLineup,
            MatchLineup awayLineup, MatchTactics homeTactics, MatchTactics awayTactics,
            MatchDaySettings settings)
        {
            return Simulate(homeClub, awayClub, homeLineup, awayLineup, homeTactics,
                awayTactics, settings, null, null);
        }

        public MatchDayResult Simulate(Club homeClub, Club awayClub, MatchLineup homeLineup,
            MatchLineup awayLineup, MatchTactics homeTactics, MatchTactics awayTactics,
            MatchDaySettings settings, IEnumerable<MatchTacticalChange> homeChanges,
            IEnumerable<MatchTacticalChange> awayChanges)
        {
            LiveSession session = BeginLiveSession(homeClub, awayClub, homeLineup, awayLineup,
                homeTactics, awayTactics, settings);

            foreach (PlannedSubstitution plan in homeLineup.PlannedSubstitutions)
                session.ScheduleSubstitution(true, plan.Minute, plan.PlayerOffId, plan.PlayerOnId);
            foreach (PlannedSubstitution plan in awayLineup.PlannedSubstitutions)
                session.ScheduleSubstitution(false, plan.Minute, plan.PlayerOffId, plan.PlayerOnId);
            foreach (MatchTacticalChange change in ValidateTacticalChanges(homeChanges))
                session.ScheduleTacticalChange(true, change.Minute, change.Tactics);
            foreach (MatchTacticalChange change in ValidateTacticalChanges(awayChanges))
                session.ScheduleTacticalChange(false, change.Minute, change.Tactics);

            while (!session.IsComplete)
                session.AdvanceOneMinute();
            return session.Result;
        }

        private static List<MatchTacticalChange> ValidateTacticalChanges(IEnumerable<MatchTacticalChange> changes)
        {
            List<MatchTacticalChange> plans = changes == null
                ? new List<MatchTacticalChange>() : changes.ToList();
            if (plans.Any(item => item == null))
                throw new ArgumentException("Tactical change entries cannot be null.", nameof(changes));
            plans = plans.OrderBy(item => item.Minute).ToList();
            if (plans.Any(item => item.Minute < 1 || item.Minute > 90))
                throw new ArgumentOutOfRangeException(nameof(changes), "Tactical changes must occur between minutes 1 and 90.");
            if (plans.Select(item => item.Minute).Distinct().Count() != plans.Count)
                throw new InvalidOperationException("Only one tactical change per team is allowed in each minute.");
            return plans;
        }

        /// <summary>Converts team morale into a small, bounded match-performance modifier.</summary>
        public static double GetTeamMoralePerformanceMultiplier(int morale)
        {
            if (morale < 0 || morale > 100)
                throw new ArgumentOutOfRangeException(nameof(morale));
            return 0.975 + morale * 0.0005;
        }

        /// <summary>
        /// Individual confidence has a smaller, bounded effect than ability or fitness:
        /// low morale reduces execution slightly, while high morale provides a modest lift.
        /// </summary>
        public static double GetPlayerMoralePerformanceMultiplier(int morale)
        {
            if (morale < 0 || morale > 100)
                throw new ArgumentOutOfRangeException(nameof(morale));
            return 0.97 + morale * 0.0006;
        }

        private static bool SimulateTeamMinute(TeamRuntime attacking, TeamRuntime defending,
            int minute, Random random, List<MatchEvent> events, bool counterAttack)
        {
            if (attacking.Active.Count == 0 || defending.Active.Count == 0) return true;

            // A possession is built over several minutes instead of rolling an unrelated
            // shot probability every minute. Passing quality and the opponent's press
            // determine whether the move progresses or breaks down.
            int possessionPhase = attacking.AdvancePossession();
            int attemptedPasses = random.Next(5, 10);
            double midfieldEdge = (attacking.MidfieldControl - defending.MidfieldControl) * 0.0015;
            double passAccuracy = Clamp(0.72 +
                (attacking.AveragePassing - 50) * 0.003 +
                midfieldEdge - defending.Tactics.Pressing * 0.0012, 0.54, 0.93);
            attacking.PassesAttempted += attemptedPasses;
            attacking.PassesCompleted += (int)Math.Round(attemptedPasses * passAccuracy);
            attacking.PossessionWeight++;

            double turnoverChance = Clamp(0.075 +
                defending.Tactics.Pressing * 0.0017 +
                (defending.AveragePressingIntensity - 50) * 0.00035 +
                (defending.AverageAnticipation - 50) * 0.00020 +
                (attacking.AverageHoldUpPlay - 50) * -0.00025 +
                (attacking.AverageRiskTaking - 50) * 0.00018 +
                (defending.AverageTeamwork - 50) * -0.00012 +
                (50 - attacking.AveragePassing) * 0.0012 -
                midfieldEdge, 0.06, 0.30);
            bool possessionLost = random.NextDouble() < turnoverChance;

            if (possessionLost)
            {
                Player tackler = defending.PickDefender(random);
                if (tackler != null)
                {
                    defending.GetStats(tackler).Tackles++;
                    events.Add(new MatchEvent(minute, MatchEventType.Tackle, defending.Club.Id,
                        tackler.FullName + " wins the ball after a pressing action"));
                }
            }
            else if (possessionPhase >= 2)
            {
                // A high defensive line squeezes space, but leaves room behind it
                // for quick attackers. Wide systems gain more from having natural wide players.
                double lineExposure = (defending.Tactics.DefensiveLine - 50) *
                    (attacking.AveragePace - defending.AverageDefensivePace) * 0.00004;
                double widePressure = Math.Max(0, attacking.Tactics.Width - 50) *
                    attacking.WideThreatCount * 0.00012;
                double wideCoverage = (defending.DefensiveWidthCoverage - 50) * 0.00045;
                double counterAttackBonus = counterAttack
                    ? (attacking.AveragePace - 50) * 0.00035 +
                      (defending.Tactics.DefensiveLine - 50) * 0.0002 +
                      attacking.Tactics.Tempo * 0.0001
                    : 0;
                double chanceQuality = (attacking.AverageAttack - defending.AverageDefence) * 0.0015 +
                    midfieldEdge * 0.65 + lineExposure + widePressure - wideCoverage + counterAttackBonus +
                    (attacking.AverageDribbling - 50) * 0.00030 +
                    (attacking.AverageLeadership - 50) * 0.00012 +
                    (attacking.AverageTeamwork - 50) * 0.00010 +
                    (attacking.Goals < defending.Goals
                        ? (attacking.AverageDetermination - 50) * 0.00035 : 0);
                double moraleFactor = GetTeamMoralePerformanceMultiplier(
                    attacking.Club.Dynamics.TeamMorale) /
                    GetTeamMoralePerformanceMultiplier(defending.Club.Dynamics.TeamMorale);
                double chemistryFactor = attacking.Club.Dynamics.Chemistry / 1000.0;
                double widthFactor = (attacking.Tactics.Width - 50) * 0.0005 *
                    (1.0 + attacking.WideThreatCount * 0.08);
                // The three-world batch showed consistently low shot volume. Raise the
                // chance-creation baseline modestly while preserving tactical and quality modifiers.
                double chance = Clamp(0.21 + attacking.Tactics.Tempo * 0.0008 +
                    attacking.Tactics.Mentality * 0.00045 + chanceQuality +
                    chemistryFactor + widthFactor + (moraleFactor - 1.0) * 0.20, 0.10, 0.38);

                if (random.NextDouble() < chance)
                {
                    possessionLost = true;
                    attacking.Shots++;
                    Player shooter = attacking.PickAttacker(random);
                    if (shooter != null) attacking.GetStats(shooter).Shots++;

                    double shotAccuracy = Clamp(0.30 +
                        attacking.AverageAttack * 0.0032 -
                        defending.AverageDefence * 0.0010, 0.28, 0.72);
                    bool onTarget = random.NextDouble() < shotAccuracy;
                    if (onTarget) attacking.ShotsOnTarget++;

                    bool scored = false;
                    if (onTarget)
                    {
                        Player goalkeeper = defending.PickGoalkeeper();
                        double keeperQuality = goalkeeper == null ? 35 :
                            defending.GetGoalkeeperQuality(goalkeeper) +
                            (goalkeeper.MentalAttributes.Anticipation - 50) * 0.04 +
                            (goalkeeper.MentalAttributes.Concentration - 50) * 0.035 +
                            (goalkeeper.MentalAttributes.Composure - 50) * 0.025 +
                            (goalkeeper.MentalAttributes.Decisions - 50) * 0.02;
                        double shooterQuality = shooter == null ? attacking.AverageAttack :
                            attacking.GetShootingQuality(shooter) +
                            shooter.MentalAttributes.Composure * 0.10 +
                            shooter.MentalAttributes.Decisions * 0.05;
                        // Slightly improve on-target conversion as well; player/keeper quality
                        // remains influential and the existing upper/lower bounds still apply.
                        double scoringChance = Clamp(0.27 +
                            (shooterQuality - keeperQuality) * 0.003 +
                            (attacking.AverageAttack - defending.AverageDefence) * 0.0012,
                            0.08, 0.42);

                        if (random.NextDouble() < scoringChance)
                        {
                            scored = true;
                            attacking.Goals++;
                            if (shooter != null) attacking.GetStats(shooter).Goals++;
                            Player assister = attacking.PickAssister(shooter, random);
                            if (assister != null) attacking.GetStats(assister).Assists++;
                            events.Add(new MatchEvent(minute, MatchEventType.Goal, attacking.Club.Id,
                                shooter == null ? "Goal" : shooter.FullName + " scores" +
                                (assister == null ? string.Empty : " (assist: " + assister.FullName + ")")));
                        }
                        else if (goalkeeper != null)
                        {
                            defending.Saves++;
                            defending.GetStats(goalkeeper).Saves++;
                            events.Add(new MatchEvent(minute, MatchEventType.Save, defending.Club.Id,
                                goalkeeper.FullName + " saves the shot"));
                        }
                    }

                    if (!scored)
                        events.Add(new MatchEvent(minute, MatchEventType.Shot, attacking.Club.Id,
                            shooter == null ? "Shot" : shooter.FullName + " shoots"));
                    if (!onTarget && random.NextDouble() < 0.24)
                    {
                        attacking.Corners++;
                        possessionLost = false;
                        events.Add(new MatchEvent(minute, MatchEventType.Corner, attacking.Club.Id,
                            "The shot is deflected behind for a corner"));
                    }
                }
                else if (random.NextDouble() < 0.16)
                {
                    Player creator = attacking.PickCreator(random);
                    if (creator != null)
                    {
                        attacking.GetStats(creator).KeyPasses++;
                        events.Add(new MatchEvent(minute, MatchEventType.KeyPass, attacking.Club.Id,
                            creator.FullName + " finds a teammate between the lines"));
                    }
                }
            }

            double foulChance = Clamp(0.12 + defending.Tactics.Pressing * 0.0008 +
                (defending.AverageDefensiveAggression - 50) * 0.00045, 0.09, 0.24);
            if (random.NextDouble() < foulChance)
            {
                defending.Fouls++;
                Player fouled = defending.PickDefender(random);
                if (fouled != null)
                {
                    PlayerStats stats = defending.GetStats(fouled);
                    double bookingChance = Clamp(0.08 + defending.Tactics.Pressing * 0.0005 +
                        (defending.AverageDefensiveAggression - 50) * 0.00035 -
                        (defending.AverageDiscipline - 50) * 0.00030 -
                        (fouled.MentalAttributes.Temperament - 50) * 0.00035 -
                        (fouled.MentalAttributes.Discipline - 50) * 0.00025, 0.03, 0.20);
                    if (random.NextDouble() < bookingChance)
                    {
                        if (stats.YellowCards == 0)
                        {
                            stats.YellowCards++;
                            defending.YellowCards++;
                            events.Add(new MatchEvent(minute, MatchEventType.YellowCard, defending.Club.Id,
                                fouled.FullName + " is booked"));
                        }
                        else
                        {
                            stats.YellowCards++;
                            stats.RedCards++;
                            defending.YellowCards++;
                            defending.SendOff(fouled);
                            events.Add(new MatchEvent(minute, MatchEventType.RedCard, defending.Club.Id,
                                fouled.FullName + " is sent off after a second booking"));
                        }
                    }
                    else
                    {
                        events.Add(new MatchEvent(minute, MatchEventType.Foul, defending.Club.Id,
                            "Foul by " + fouled.FullName));
                    }
                }
            }

            if (possessionLost)
                events.Add(new MatchEvent(minute, MatchEventType.PossessionChange,
                    defending.Club.Id, defending.Club.Name + " wins possession"));

            return possessionLost;
        }

        private static bool SimulateTeamMinuteLegacy(TeamRuntime attacking, TeamRuntime defending,
            int minute, Random random, List<MatchEvent> events)
        {
            if (attacking.Active.Count == 0 || defending.Active.Count == 0) return true;
            bool possessionLost = false;
            bool shotTaken = false;
            int tempo = attacking.Tactics.Tempo;
            int mentality = attacking.Tactics.Mentality;
            double chance = 0.06 + tempo * 0.00044 + mentality * 0.00024;
            chance *= 1.0 + (attacking.AverageAttack - defending.AverageDefence) / 250.0;
            chance *= 1.0 + attacking.Club.Dynamics.Chemistry / 500.0;
            chance *= GetTeamMoralePerformanceMultiplier(attacking.Club.Dynamics.TeamMorale) /
                GetTeamMoralePerformanceMultiplier(defending.Club.Dynamics.TeamMorale);
            chance *= 0.90 + attacking.Tactics.Width / 500.0;
            if (random.NextDouble() < Clamp(chance, 0.025, 0.18))
            {
                shotTaken = true;
                possessionLost = true;
                attacking.Shots++;
                Player shooter = attacking.PickAttacker(random);
                if (shooter != null) attacking.GetStats(shooter).Shots++;
                bool onTarget = random.NextDouble() < 0.32 + attacking.AverageAttack / 500.0;
                if (onTarget) attacking.ShotsOnTarget++;
                bool scored = false;
                if (onTarget)
                {
                    Player goalkeeper = defending.PickGoalkeeper();
                    double keeperQuality = goalkeeper == null ? 35 : defending.GetGoalkeeperQuality(goalkeeper);
                    double scoringChance = Clamp(0.55 +
                        (attacking.AverageAttack - defending.AverageDefence) / 200.0 -
                        keeperQuality / 300.0, 0.08, 0.62);
                    if (random.NextDouble() < scoringChance)
                    {
                        scored = true;
                        attacking.Goals++;
                        if (shooter != null) attacking.GetStats(shooter).Goals++;
                        Player assister = attacking.PickAssister(shooter, random);
                        if (assister != null) attacking.GetStats(assister).Assists++;
                        events.Add(new MatchEvent(minute, MatchEventType.Goal, attacking.Club.Id,
                            shooter == null ? "Goal" : shooter.FullName + " scores" +
                            (assister == null ? string.Empty : " (assist: " + assister.FullName + ")")));
                    }
                    else if (goalkeeper != null)
                    {
                        defending.Saves++;
                        defending.GetStats(goalkeeper).Saves++;
                        events.Add(new MatchEvent(minute, MatchEventType.Save, defending.Club.Id,
                            goalkeeper.FullName + " makes a save"));
                    }
                }
                if (!scored)
                    events.Add(new MatchEvent(minute, MatchEventType.Shot, attacking.Club.Id,
                        shooter == null ? "Shot" : shooter.FullName + " shoots"));

            }

            if (!shotTaken && random.NextDouble() < 0.13)
            {
                Player creator = attacking.PickCreator(random);
                if (creator != null)
                {
                    attacking.GetStats(creator).KeyPasses++;
                    events.Add(new MatchEvent(minute, MatchEventType.KeyPass, attacking.Club.Id,
                        creator.FullName + " creates a chance"));
                }
            }
            if (!shotTaken && random.NextDouble() < 0.28)
            {
                possessionLost = true;
                Player tackler = defending.PickDefender(random);
                if (tackler != null)
                {
                    defending.GetStats(tackler).Tackles++;
                    events.Add(new MatchEvent(minute, MatchEventType.Tackle, defending.Club.Id,
                        tackler.FullName + " wins the ball"));
                }
            }

            attacking.PossessionWeight += 1 + attacking.Tactics.Tempo / 35 + attacking.Tactics.Width / 100 + attacking.Lineup.Formation.Midfielders / 3;
            int minutePasses = random.Next(5, 13);
            attacking.PassesAttempted += minutePasses;
            attacking.PassesCompleted += (int)Math.Round(minutePasses * (0.72 + attacking.AveragePassing / 5000.0));
            if (!shotTaken && random.NextDouble() < 0.07) { attacking.Corners++; events.Add(new MatchEvent(minute, MatchEventType.Corner, attacking.Club.Id, "Corner")); }
            if (random.NextDouble() < 0.12)
            {
                defending.Fouls++;
                Player fouled = defending.PickDefender(random);
                if (fouled != null)
                {
                    PlayerStats stats = defending.GetStats(fouled);
                    if (random.NextDouble() < 0.13)
                    {
                        if (stats.YellowCards == 0)
                        {
                            stats.YellowCards++;
                            defending.YellowCards++;
                            events.Add(new MatchEvent(minute, MatchEventType.YellowCard, defending.Club.Id, fouled.FullName + " booked"));
                        }
                        else
                        {
                            stats.YellowCards++;
                            stats.RedCards++;
                            defending.YellowCards++;
                            defending.SendOff(fouled);
                            events.Add(new MatchEvent(minute, MatchEventType.RedCard, defending.Club.Id, fouled.FullName + " sent off"));
                        }
                    }
                    else events.Add(new MatchEvent(minute, MatchEventType.Foul, defending.Club.Id, "Foul by " + fouled.FullName));
                }
            }
            return possessionLost;
        }

        private static void RecordPerformances(TeamRuntime team, TeamRuntime opponent,
            MatchDaySettings settings, List<MatchPlayerPerformance> output)
        {
            foreach (Player player in team.AllMatchPlayers)
            {
                PlayerStats stats = team.GetStats(player);
                int minutes = stats.Minutes;
                decimal rating = MatchPlayerRatingCalculator.Calculate(player, minutes,
                    stats.Goals, stats.Assists, stats.YellowCards, stats.RedCards,
                    stats.Shots, stats.KeyPasses, stats.Tackles, stats.Saves,
                    team.Goals, opponent.Goals);
                bool cleanSheet = opponent.Goals == 0 && minutes >= 60;
                if (minutes > 0)
                {
                    player.CareerHistory.RecordMatch(settings.SeasonNumber,
                        new PlayerMatchContribution(minutes, stats.Goals, stats.Assists,
                            stats.YellowCards, stats.RedCards, cleanSheet, rating, stats.Saves,
                            stats.Shots, stats.KeyPasses, stats.Tackles));
                    int effectiveIntensity = Clamp(settings.MatchIntensity +
                        (int)Math.Round((team.AverageTacticalLoad - 50) * 0.35), 1, 100);
                    PlayerConditionEngine.ApplyMatch(player, settings.MatchDate, minutes,
                        effectiveIntensity, settings.Seed ^ StableHash(player.Id));
                }
                player.Condition.ApplyMatchdayMorale(minutes, rating,
                    team.Goals > opponent.Goals, team.Goals == opponent.Goals);
                output.Add(new MatchPlayerPerformance(player, minutes, stats.Goals, stats.Assists,
                    stats.YellowCards, stats.RedCards, stats.Shots, stats.KeyPasses, stats.Tackles, stats.Saves, rating));
            }
        }

        private static int StableHash(string value)
        {
            unchecked { int hash = 17; foreach (char c in value) hash = hash * 31 + c; return hash; }
        }

        private static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;
        private static double Clamp(double value, double min, double max) => value < min ? min : value > max ? max : value;

        private sealed class TeamRuntime
        {
            public Club Club { get; }
            public MatchLineup Lineup { get; }
            public MatchTactics Tactics { get; private set; }
            public List<Player> Active { get; } = new List<Player>();
            public List<Player> AllMatchPlayers { get; } = new List<Player>();
            private readonly List<Player> _bench;
            private readonly Dictionary<string, MatchPlayerInstruction> _instructions;
            private readonly Dictionary<string, PlayerStats> _stats = new Dictionary<string, PlayerStats>(StringComparer.Ordinal);
            private readonly MatchStaffImpact _staffImpact;
            private readonly int _simulationVersion;
            public int Goals, Shots, ShotsOnTarget, Corners, Fouls, PassesAttempted, PassesCompleted, YellowCards, RedCards, Saves, PossessionWeight;
            public int PossessionProgress { get; private set; }
            private int _tacticalLoadTotal, _tacticalLoadMinutes;
            public int AverageTacticalLoad => _tacticalLoadMinutes == 0 ? 50 : _tacticalLoadTotal / _tacticalLoadMinutes;
            public double AverageAttack => Active.Count == 0 ? 0 :
                Active.Average(player => ((_simulationVersion >= 2
                    ? MatchPlayerSkillCalculator.GetAttacking(player.Attributes, RoleFor(player).ToString())
                    : (player.Attributes.Shooting + player.Attributes.Technique + player.Attributes.Pace) / 3.0)
                    + (player.MentalAttributes.Composure - 50) * 0.025
                    + (player.Behavior.OffBallMovement - 50) * 0.035
                    + (player.Behavior.RunsInBehind - 50) * 0.02
                    + (player.Behavior.Flair - 50) * 0.018
                    + (player.Behavior.RiskTaking - 50) * 0.012
                    + RoleAttackBonus(player) + FocusAttackBonus(player))
                    * (1.0 - FatiguePenalty(player) / 100.0) * GetPlayerMoralePerformanceMultiplier(player.Condition.Morale))
                    * (1.0 + (Lineup.Formation.Forwards - 3) * 0.012) + _staffImpact.AttackBonus;
            public double AverageDefence => Active.Count == 0 ? 0 :
                Active.Average(player => ((_simulationVersion >= 2
                    ? MatchPlayerSkillCalculator.GetDefending(player.Attributes, RoleFor(player).ToString())
                    : (player.Attributes.Defending + player.Attributes.Physical + player.Attributes.Stamina) / 3.0)
                    + (player.MentalAttributes.Anticipation - 50) * 0.035
                    + (player.MentalAttributes.Concentration - 50) * 0.02
                    + (player.Behavior.PositionalDiscipline - 50) * 0.035)
                    * (1.0 - FatiguePenalty(player) / 100.0) * GetPlayerMoralePerformanceMultiplier(player.Condition.Morale))
                + Tactics.DefensiveLine * 0.05 + Tactics.Pressing * 0.04
                + Active.Average(player => RoleDefenceBonus(player) + FocusDefenceBonus(player))
                * (1.0 + (Lineup.Formation.Defenders - 4) * 0.012) + _staffImpact.DefenceBonus;
            public double AveragePassing => Active.Count == 0 ? 0 :
                Active.Average(player => ((_simulationVersion >= 2
                    ? MatchPlayerSkillCalculator.GetPassing(player.Attributes, RoleFor(player).ToString())
                    : player.Attributes.Passing * 0.75 + player.Attributes.Technique * 0.25) +
                    (player.MentalAttributes.Vision - 50) * 0.05 +
                    (player.MentalAttributes.Decisions - 50) * 0.035 +
                    (player.MentalAttributes.Teamwork - 50) * 0.02) *
                    (1.0 - FatiguePenalty(player) / 100.0) * GetPlayerMoralePerformanceMultiplier(player.Condition.Morale)) +
                (Lineup.Formation.Midfielders - 3) * 1.5 + _staffImpact.PassingBonus;
            public double AveragePace => Active.Count == 0 ? 0 :
                Active.Average(player => (_simulationVersion >= 2
                    ? MatchPlayerSkillCalculator.GetPace(player.Attributes) : player.Attributes.Pace) * (1.0 - FatiguePenalty(player) / 100.0) * GetPlayerMoralePerformanceMultiplier(player.Condition.Morale));
            public double AverageDefensivePace
            {
                get
                {
                    List<Player> defenders = Active.Where(player =>
                        RoleFor(player) == MatchPlayerRole.CentreBack ||
                        RoleFor(player) == MatchPlayerRole.FullBack).ToList();
                    if (defenders.Count == 0) return AveragePace;
                    return defenders.Average(player =>
                        (_simulationVersion >= 2 ? MatchPlayerSkillCalculator.GetPace(player.Attributes) : player.Attributes.Pace) * (1.0 - FatiguePenalty(player) / 100.0) * GetPlayerMoralePerformanceMultiplier(player.Condition.Morale));
                }
            }
            public int WideThreatCount => Active.Count(player =>
                RoleFor(player) == MatchPlayerRole.Winger || RoleFor(player) == MatchPlayerRole.FullBack);
            public double AveragePressingIntensity => Active.Count == 0 ? 50 :
                Active.Average(player => player.Behavior.PressingIntensity);
            public double AverageDefensiveAggression => Active.Count == 0 ? 50 :
                Active.Average(player => player.Behavior.DefensiveAggression);
            public double AverageDiscipline => Active.Count == 0 ? 50 :
                Active.Average(player => player.MentalAttributes.Discipline);
            public double AverageAnticipation => Active.Count == 0 ? 50 :
                Active.Average(player => player.MentalAttributes.Anticipation);
            public double AverageHoldUpPlay => Active.Count == 0 ? 50 :
                Active.Average(player => player.Behavior.HoldsUpPlay);
            public double AverageDribbling => Active.Count == 0 ? 50 :
                Active.Average(player => player.Behavior.DribblingTendency);
            public double AverageLeadership => Active.Count == 0 ? 50 :
                Active.Average(player => player.MentalAttributes.Leadership);
            public double AverageDetermination => Active.Count == 0 ? 50 :
                Active.Average(player => player.MentalAttributes.Determination);
            public double AverageRiskTaking => Active.Count == 0 ? 50 :
                Active.Average(player => player.Behavior.RiskTaking);
            public double AverageTeamwork => Active.Count == 0 ? 50 :
                Active.Average(player => player.MentalAttributes.Teamwork);
            public double DefensiveWidthCoverage
            {
                get
                {
                    List<Player> wideDefenders = Active.Where(player =>
                        RoleFor(player) == MatchPlayerRole.FullBack ||
                        (RoleFor(player) == MatchPlayerRole.Winger &&
                         (FocusFor(player) == MatchPlayerFocus.Defend ||
                          FocusFor(player) == MatchPlayerFocus.HoldPosition))).ToList();
                    if (wideDefenders.Count == 0) return AverageDefence;
                    return wideDefenders.Average(player =>
                        ((_simulationVersion >= 2
                            ? MatchPlayerSkillCalculator.GetDefending(player.Attributes, RoleFor(player).ToString()) * 0.70 + MatchPlayerSkillCalculator.GetStamina(player.Attributes) * 0.30
                            : player.Attributes.Defending * 0.70 + player.Attributes.Stamina * 0.30) + FocusDefenceBonus(player)) *
                        (1.0 - FatiguePenalty(player) / 100.0) * GetPlayerMoralePerformanceMultiplier(player.Condition.Morale));
                }
            }
            public double MidfieldControl
            {
                get
                {
                    List<Player> midfielders = Active.Where(player =>
                        RoleFor(player) == MatchPlayerRole.DefensiveMidfielder ||
                        RoleFor(player) == MatchPlayerRole.CentralMidfielder ||
                        RoleFor(player) == MatchPlayerRole.AttackingMidfielder).ToList();
                    if (midfielders.Count == 0) return AveragePassing;
                    return midfielders.Average(player =>
                        ((_simulationVersion >= 2
                            ? MatchPlayerSkillCalculator.GetPassing(player.Attributes, RoleFor(player).ToString()) * 0.70 + MatchPlayerSkillCalculator.GetBallControl(player.Attributes) * 0.30
                            : player.Attributes.Passing * 0.60 + player.Attributes.Technique * 0.30) +
                         player.MentalAttributes.Vision * 0.05 +
                         player.MentalAttributes.Decisions * 0.05) *
                        (1.0 - FatiguePenalty(player) / 100.0) * GetPlayerMoralePerformanceMultiplier(player.Condition.Morale)) +
                        (Lineup.Formation.Midfielders - 3) * 1.5;
                }
            }

            public TeamRuntime(Club club, MatchLineup lineup, MatchTactics tactics, int simulationVersion)
            {
                Club = club; Lineup = lineup; Tactics = tactics;
                _simulationVersion = simulationVersion;
                _staffImpact = MatchStaffImpact.Evaluate(club);
                Active.AddRange(lineup.StartingEleven);
                _bench = lineup.Bench.ToList();
                AllMatchPlayers.AddRange(lineup.StartingEleven);
                AllMatchPlayers.AddRange(lineup.Bench);
                foreach (Player player in AllMatchPlayers) _stats.Add(player.Id, new PlayerStats());
                _instructions = lineup.Instructions.ToDictionary(item => item.PlayerId, item => item, StringComparer.Ordinal);
            }

            public PlayerStats GetStats(Player player) => _stats[player.Id];
            public int AdvancePossession()
            {
                PossessionProgress = Math.Min(8, PossessionProgress + 1);
                return PossessionProgress;
            }
            public void ResetPossession() { PossessionProgress = 0; }
            public IReadOnlyList<MatchPlayerInstruction> InstructionSnapshot => _instructions.Values.ToList().AsReadOnly();
            private int RoleAttackBonus(Player player)
            {
                MatchPlayerRole role = RoleFor(player);
                return role == MatchPlayerRole.Striker ? 8 : role == MatchPlayerRole.Winger ? 5 :
                    role == MatchPlayerRole.AttackingMidfielder ? 3 : 0;
            }
            private int RoleDefenceBonus(Player player)
            {
                MatchPlayerRole role = RoleFor(player);
                return role == MatchPlayerRole.CentreBack ? 7 : role == MatchPlayerRole.FullBack ? 4 :
                    role == MatchPlayerRole.DefensiveMidfielder ? 5 : 0;
            }
            private int FocusAttackBonus(Player player)
            {
                MatchPlayerFocus focus = FocusFor(player);
                return focus == MatchPlayerFocus.Attack ? 5 : focus == MatchPlayerFocus.Defend ? -3 :
                    focus == MatchPlayerFocus.Roam ? 2 : 0;
            }
            private int FocusDefenceBonus(Player player)
            {
                MatchPlayerFocus focus = FocusFor(player);
                return focus == MatchPlayerFocus.Defend ? 4 : focus == MatchPlayerFocus.Press ? 3 :
                    focus == MatchPlayerFocus.HoldPosition ? 2 : focus == MatchPlayerFocus.Attack ? -2 : 0;
            }
            private MatchPlayerRole RoleFor(Player player)
            {
                if (_instructions.TryGetValue(player.Id, out MatchPlayerInstruction instruction)) return instruction.Role;
                string position = player.PrimaryPosition;
                if (position.IndexOf("Goalkeeper", StringComparison.OrdinalIgnoreCase) >= 0) return MatchPlayerRole.Goalkeeper;
                if (position.IndexOf("Centre Back", StringComparison.OrdinalIgnoreCase) >= 0) return MatchPlayerRole.CentreBack;
                if (position.IndexOf("Back", StringComparison.OrdinalIgnoreCase) >= 0) return MatchPlayerRole.FullBack;
                if (position.IndexOf("Defensive Midfielder", StringComparison.OrdinalIgnoreCase) >= 0) return MatchPlayerRole.DefensiveMidfielder;
                if (position.IndexOf("Attacking Midfielder", StringComparison.OrdinalIgnoreCase) >= 0) return MatchPlayerRole.AttackingMidfielder;
                if (position.IndexOf("Midfielder", StringComparison.OrdinalIgnoreCase) >= 0) return MatchPlayerRole.CentralMidfielder;
                if (position.IndexOf("Winger", StringComparison.OrdinalIgnoreCase) >= 0) return MatchPlayerRole.Winger;
                return MatchPlayerRole.Striker;
            }
            private double FatiguePenalty(Player player)
            {
                double playingLoad = _stats[player.Id].Minutes / 90.0;
                double stamina = _simulationVersion >= 2 ? MatchPlayerSkillCalculator.GetStamina(player.Attributes) : player.Attributes.Stamina;
                double staminaFactor = (100 - stamina) * 0.07;
                double fitnessFactor = (100 - player.Condition.Fitness) * 0.04;
                double tacticalLoad = (Tactics.Pressing + Tactics.Tempo) / 200.0 * 5.0;
                double individualPressingLoad = player.Behavior.PressingIntensity / 100.0 * 2.0;
                double workRateLoad = 0.85 + player.MentalAttributes.WorkRate * 0.003;
                return Math.Min(24.0, playingLoad *
                    (staminaFactor + fitnessFactor + tacticalLoad + individualPressingLoad) * workRateLoad);
            }
            private MatchPlayerFocus FocusFor(Player player) =>
                _instructions.TryGetValue(player.Id, out MatchPlayerInstruction instruction)
                    ? instruction.Focus : MatchPlayerFocus.Balanced;
            public Player PickGoalkeeper() => Active.FirstOrDefault(player =>
                player.PrimaryPosition.IndexOf("Goalkeeper", StringComparison.OrdinalIgnoreCase) >= 0)
                ?? Active.OrderByDescending(player => _simulationVersion >= 2
                    ? MatchPlayerSkillCalculator.GetGoalkeeper(player.Attributes)
                    : player.Attributes.Defending + player.Attributes.Physical).FirstOrDefault();
            public double GetGoalkeeperQuality(Player player) =>
                _simulationVersion >= 2
                    ? MatchPlayerSkillCalculator.GetGoalkeeper(player.Attributes)
                    : player.Attributes.Defending * 0.35 + player.Attributes.Physical * 0.20 +
                      player.Attributes.Technique * 0.20 + player.Attributes.Pace * 0.10 +
                      player.Attributes.Stamina * 0.15;
            public double GetShootingQuality(Player player) =>
                _simulationVersion >= 2
                    ? MatchPlayerSkillCalculator.GetShooting(player.Attributes, RoleFor(player).ToString()) * 0.72 +
                      player.Attributes.Technique * 0.13
                    : player.Attributes.Shooting * 0.58 + player.Attributes.Technique * 0.27;
            public Player PickCreator(Random random)
            {
                Func<Player, double> score = player =>
                    ((_simulationVersion >= 2 ? MatchPlayerSkillCalculator.GetPassing(player.Attributes, RoleFor(player).ToString()) * 0.80
                        : player.Attributes.Passing * 0.55 + player.Attributes.Technique * 0.25) +
                    player.MentalAttributes.Vision * 0.10 +
                    player.MentalAttributes.Decisions * 0.06 +
                    player.MentalAttributes.Teamwork * 0.04 +
                    player.Behavior.RiskTaking * 0.04 +
                    (RoleFor(player) == MatchPlayerRole.CentralMidfielder ||
                     RoleFor(player) == MatchPlayerRole.AttackingMidfielder ? 8 : 0) +
                    (FocusFor(player) == MatchPlayerFocus.Roam ? 5 : 0)) *
                    (1.0 - FatiguePenalty(player) / 100.0);
                List<Player> candidates = Active.OrderByDescending(score)
                    .Take(Math.Max(1, (Active.Count + 1) / 2)).ToList();
                return PickWeightedPlayer(candidates, score, random);
            }
            public void ApplyTactics(MatchTactics tactics) { Tactics = tactics ?? throw new ArgumentNullException(nameof(tactics)); }
            public void ApplyInstruction(MatchPlayerInstruction instruction)
            {
                if (!_stats.ContainsKey(instruction.PlayerId))
                    throw new InvalidOperationException("Individual instructions must target a selected match-squad player.");
                _instructions[instruction.PlayerId] = instruction;
            }
            public void TickMinute()
            {
                _tacticalLoadTotal += (Tactics.Pressing + Tactics.Tempo) / 2;
                _tacticalLoadMinutes++;
                foreach (Player player in Active) _stats[player.Id].Minutes++;
            }
            public Player FindActive(string id) => Active.FirstOrDefault(player => player.Id == id);
            public Player FindBench(string id) => _bench.FirstOrDefault(player => player.Id == id);
            public void Substitute(Player outgoing, Player incoming)
            {
                int index = Active.IndexOf(outgoing);
                if (index < 0 || !_bench.Remove(incoming)) return;
                Active[index] = incoming;
            }
            public void SendOff(Player player)
            {
                Active.Remove(player);
                RedCards++;
            }
            public Player PickAttacker(Random random)
            {
                Func<Player, double> score = player =>
                    ((_simulationVersion >= 2 ? MatchPlayerSkillCalculator.GetAttacking(player.Attributes, RoleFor(player).ToString()) * 0.68
                        : player.Attributes.Shooting * 0.52 + player.Attributes.Technique * 0.20 + player.Attributes.Pace * 0.12) + player.MentalAttributes.Composure * 0.08 +
                    player.MentalAttributes.Decisions * 0.04 +
                    player.Behavior.OffBallMovement * 0.06 +
                    player.Behavior.RunsInBehind * 0.04 +
                    player.Behavior.LongShotTendency * 0.02 +
                    RoleAttackBonus(player) + FocusAttackBonus(player)) *
                    (1.0 - FatiguePenalty(player) / 100.0);
                List<Player> candidates = Active.OrderByDescending(score)
                    .Take(Math.Max(1, (Active.Count + 1) / 2)).ToList();
                return PickWeightedPlayer(candidates, score, random);
            }
            public Player PickAssister(Player shooter, Random random)
            {
                Func<Player, double> score = player =>
                    ((_simulationVersion >= 2 ? MatchPlayerSkillCalculator.GetPassing(player.Attributes, RoleFor(player).ToString()) * 0.80
                        : player.Attributes.Passing * 0.55 + player.Attributes.Technique * 0.25) +
                    player.MentalAttributes.Vision * 0.10 +
                    player.MentalAttributes.Teamwork * 0.06 +
                    player.MentalAttributes.Decisions * 0.04 +
                    (RoleFor(player) == MatchPlayerRole.CentralMidfielder ||
                     RoleFor(player) == MatchPlayerRole.AttackingMidfielder ? 7 : 0) +
                    (FocusFor(player) == MatchPlayerFocus.Roam ? 4 : 0)) *
                    (1.0 - FatiguePenalty(player) / 100.0);
                List<Player> candidates = Active.Where(player => shooter == null || player.Id != shooter.Id)
                    .OrderByDescending(score)
                    .Take(Math.Max(1, (Active.Count + 1) / 2)).ToList();
                if (candidates.Count == 0 || random.NextDouble() > 0.72) return null;
                return PickWeightedPlayer(candidates, score, random);
            }
            public Player PickDefender(Random random)
            {
                Func<Player, double> score = player =>
                    ((_simulationVersion >= 2 ? MatchPlayerSkillCalculator.GetDefending(player.Attributes, RoleFor(player).ToString()) * 0.80
                        : player.Attributes.Defending * 0.45 + player.Attributes.Physical * 0.20 + player.Attributes.Stamina * 0.15) + player.MentalAttributes.Anticipation * 0.08 +
                    player.MentalAttributes.Decisions * 0.04 +
                    player.Behavior.PositionalDiscipline * 0.04 +
                    player.Behavior.DefensiveAggression * 0.04 +
                    RoleDefenceBonus(player) + FocusDefenceBonus(player)) *
                    (1.0 - FatiguePenalty(player) / 100.0);
                List<Player> candidates = Active.OrderByDescending(score)
                    .Take(Math.Max(1, (Active.Count + 1) / 2)).ToList();
                return PickWeightedPlayer(candidates, score, random);
            }
            private static Player PickWeightedPlayer(List<Player> candidates,
                Func<Player, double> score, Random random)
            {
                if (candidates == null || candidates.Count == 0) return null;
                double minimum = candidates.Min(score);
                double totalWeight = candidates.Sum(player => Math.Max(1.0, score(player) - minimum + 2.0));
                double roll = random.NextDouble() * totalWeight;
                foreach (Player player in candidates)
                {
                    roll -= Math.Max(1.0, score(player) - minimum + 2.0);
                    if (roll < 0) return player;
                }
                return candidates[candidates.Count - 1];
            }
            public MatchTeamStatistics CreateStatistics(int possession) => new MatchTeamStatistics(
                Club.Id, Goals, Shots, ShotsOnTarget, possession, Corners, Fouls, PassesAttempted,
                Math.Min(PassesAttempted, PassesCompleted), YellowCards, RedCards, Saves);
        }

        private sealed class PlayerStats
        {
            public int Minutes = 0;
            public int Goals, Assists, YellowCards, RedCards, Shots, KeyPasses, Tackles, Saves;
        }
    }
}