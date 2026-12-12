using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Tactiqon.Domain;
using Tactiqon.Domain.Clubs;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>
    /// Deterministic checkpoint for an active live match. Restoration replays the
    /// authoritative simulation from its original seed and manager decision journal.
    /// </summary>
    [Serializable]
    public sealed class LiveMatchControllerSaveSnapshot
    {
        public const int CurrentSchemaVersion = 1;
        public int SchemaVersion = CurrentSchemaVersion;
        public const int CurrentSimulationVersion = MatchDaySettings.CurrentSimulationVersion;
        public int SimulationVersion = CurrentSimulationVersion;
        public string HomeClubId, AwayClubId, MatchDate, MatchId;
        public int HomeTeam, AwayTeam, Seed, SeasonNumber, MatchIntensity;
        public string[] HomeStarters, HomeBench, AwayStarters, AwayBench;
        public PlannedSubstitutionData[] HomePlannedSubs, AwayPlannedSubs;
        public InstructionData[] HomeInstructions, AwayInstructions;
        public FormationData HomeFormation, AwayFormation;
        public TacticsData HomeStartingTactics, AwayStartingTactics;
        public DecisionData[] Decisions;
        public int CurrentMinute, SpeedMultiplier, PlaybackState;
        public double MinuteProgress;

        public static LiveMatchControllerSaveSnapshot Capture(LiveMatchController controller,
            Club home, Club away, MatchLineup homeLineup, MatchLineup awayLineup,
            MatchTactics homeTactics, MatchTactics awayTactics, MatchDaySettings settings,
            IReadOnlyList<LiveMatchDecisionData> decisions)
        {
            var snapshot = new LiveMatchControllerSaveSnapshot
            {
                HomeClubId = home.Id, AwayClubId = away.Id,
                HomeTeam = (int)homeLineup.Team, AwayTeam = (int)awayLineup.Team,
                Seed = settings.Seed, SeasonNumber = settings.SeasonNumber,
                SimulationVersion = settings.SimulationVersion,
                MatchDate = settings.MatchDate.ToString("O", CultureInfo.InvariantCulture),
                MatchIntensity = settings.MatchIntensity,
                MatchId = string.IsNullOrWhiteSpace(settings.MatchId)
                    ? CreateFallbackMatchId(home.Id, away.Id, settings.SeasonNumber,
                        settings.MatchDate, settings.Seed)
                    : settings.MatchId,
                HomeStarters = homeLineup.StartingEleven.Select(p => p.Id).ToArray(),
                HomeBench = homeLineup.Bench.Select(p => p.Id).ToArray(),
                AwayStarters = awayLineup.StartingEleven.Select(p => p.Id).ToArray(),
                AwayBench = awayLineup.Bench.Select(p => p.Id).ToArray(),
                HomePlannedSubs = homeLineup.PlannedSubstitutions.Select(PlannedSubstitutionData.Capture).ToArray(),
                AwayPlannedSubs = awayLineup.PlannedSubstitutions.Select(PlannedSubstitutionData.Capture).ToArray(),
                HomeInstructions = homeLineup.Instructions.Select(InstructionData.Capture).ToArray(),
                AwayInstructions = awayLineup.Instructions.Select(InstructionData.Capture).ToArray(),
                HomeFormation = FormationData.Capture(homeLineup.Formation),
                AwayFormation = FormationData.Capture(awayLineup.Formation),
                HomeStartingTactics = TacticsData.Capture(homeTactics),
                AwayStartingTactics = TacticsData.Capture(awayTactics),
                Decisions = decisions.Select(DecisionData.Capture).ToArray(),
                CurrentMinute = controller.CurrentMinute,
                SpeedMultiplier = controller.SpeedMultiplier,
                PlaybackState = (int)controller.State,
                MinuteProgress = controller.MinuteProgress
            };
            snapshot.Validate();
            return snapshot;
        }

        public void Validate()
        {
            if (SchemaVersion != CurrentSchemaVersion)
                throw new NotSupportedException("Unsupported live-match save schema version: " + SchemaVersion);
            if (SimulationVersion < 1 || SimulationVersion > CurrentSimulationVersion)
                throw new NotSupportedException("This live-match checkpoint was created by an incompatible simulation version.");
            DateTime date;
            if (string.IsNullOrWhiteSpace(HomeClubId) || string.IsNullOrWhiteSpace(AwayClubId) ||
                HomeClubId == AwayClubId || !Enum.IsDefined(typeof(ClubTeamType), HomeTeam) ||
                !Enum.IsDefined(typeof(ClubTeamType), AwayTeam) || SeasonNumber < 1 ||
                MatchIntensity < 1 || MatchIntensity > 100 ||
                !DateTime.TryParse(MatchDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out date) ||
                HomeStarters == null || HomeStarters.Length != 11 || HomeBench == null || HomeBench.Length > 9 ||
                AwayStarters == null || AwayStarters.Length != 11 || AwayBench == null || AwayBench.Length > 9 ||
                HomePlannedSubs == null || AwayPlannedSubs == null || HomeInstructions == null ||
                AwayInstructions == null || HomeFormation == null || AwayFormation == null ||
                HomeStartingTactics == null || AwayStartingTactics == null || Decisions == null ||
                CurrentMinute < 0 || CurrentMinute >= 90 || SpeedMultiplier < 1 || SpeedMultiplier > 3 ||
                !Enum.IsDefined(typeof(MatchPlaybackState), PlaybackState) ||
                (MatchPlaybackState)PlaybackState == MatchPlaybackState.Ready ||
                (MatchPlaybackState)PlaybackState == MatchPlaybackState.FullTime ||
                ((MatchPlaybackState)PlaybackState == MatchPlaybackState.HalfTime && CurrentMinute != 45) ||
                double.IsNaN(MinuteProgress) || double.IsInfinity(MinuteProgress) ||
                MinuteProgress < CurrentMinute || MinuteProgress >= CurrentMinute + 1.000001)
                throw new FormatException("Saved live-match checkpoint is invalid.");
            ValidateUniquePlayers(HomeStarters, HomeBench);
            ValidateUniquePlayers(AwayStarters, AwayBench);
            HomeFormation.Validate(); AwayFormation.Validate();
            HomeStartingTactics.Validate(); AwayStartingTactics.Validate();
            foreach (PlannedSubstitutionData item in HomePlannedSubs)
            {
                if (item == null) throw new FormatException("Saved home lineup contains an empty planned substitution.");
                item.Validate();
            }
            foreach (PlannedSubstitutionData item in AwayPlannedSubs)
            {
                if (item == null) throw new FormatException("Saved away lineup contains an empty planned substitution.");
                item.Validate();
            }
            foreach (InstructionData item in HomeInstructions.Concat(AwayInstructions))
            {
                if (item == null) throw new FormatException("Saved lineups contain an empty player instruction.");
                item.Validate();
            }
            int previousMinute = -1;
            foreach (DecisionData decision in Decisions)
            {
                if (decision == null) throw new FormatException("Live-match decision journal contains an empty entry.");
                decision.Validate();
                if (decision.Minute < previousMinute || decision.Minute > CurrentMinute)
                    throw new FormatException("Live-match decisions are not ordered within the saved match time.");
                previousMinute = decision.Minute;
            }
        }

        public string ToJson()
        {
            Validate();
            return UnityEngine.JsonUtility.ToJson(this, false);
        }

        public static LiveMatchControllerSaveSnapshot FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentException("Live-match checkpoint JSON is empty.", nameof(json));
            LiveMatchControllerSaveSnapshot snapshot;
            try { snapshot = UnityEngine.JsonUtility.FromJson<LiveMatchControllerSaveSnapshot>(json); }
            catch (Exception exception) { throw new FormatException("Live-match checkpoint JSON is invalid.", exception); }
            if (snapshot == null) throw new FormatException("Live-match checkpoint is empty.");
            snapshot.Validate();
            return snapshot;
        }

        public LiveMatchController Restore(GeneratedFootballWorld world, MatchDaySimulator simulator = null)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            Validate();
            if (!world.Clubs.TryGetValue(HomeClubId, out Club home) ||
                !world.Clubs.TryGetValue(AwayClubId, out Club away))
                throw new FormatException("Saved live match references a club missing from the restored world.");
            var homeLineup = RestoreLineup(home, (ClubTeamType)HomeTeam, HomeStarters, HomeBench,
                HomePlannedSubs, HomeFormation, HomeInstructions);
            var awayLineup = RestoreLineup(away, (ClubTeamType)AwayTeam, AwayStarters, AwayBench,
                AwayPlannedSubs, AwayFormation, AwayInstructions);
            DateTime matchDate = DateTime.Parse(MatchDate,
                CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            // Older checkpoints may deserialize an unset optional string as empty rather than null.
            // Recreate the same deterministic identity used by MatchDaySimulator in that case.
            string effectiveMatchId = string.IsNullOrWhiteSpace(MatchId)
                ? CreateFallbackMatchId(HomeClubId, AwayClubId, SeasonNumber, matchDate, Seed)
                : MatchId;
            var settings = new MatchDaySettings(Seed, SeasonNumber,
                matchDate, MatchIntensity, effectiveMatchId, SimulationVersion);
            var controller = new LiveMatchController(home, away, homeLineup, awayLineup,
                HomeStartingTactics.Restore(), AwayStartingTactics.Restore(), settings, simulator);
            controller.Start();

            int decisionIndex = 0;
            ApplyDecisionsAtMinute(controller, ref decisionIndex, 0);
            while (controller.CurrentMinute < CurrentMinute)
            {
                if (controller.State == MatchPlaybackState.HalfTime)
                    controller.ContinueAfterHalfTime();
                controller.AdvanceFrame(2.0); // one authoritative minute at 1x
                ApplyDecisionsAtMinute(controller, ref decisionIndex, controller.CurrentMinute);
            }
            ApplyDecisionsAtMinute(controller, ref decisionIndex, CurrentMinute);

            MatchPlaybackState savedState = (MatchPlaybackState)PlaybackState;
            if (savedState == MatchPlaybackState.Running && controller.State == MatchPlaybackState.HalfTime)
                controller.ContinueAfterHalfTime();
            else if (savedState == MatchPlaybackState.Paused && controller.State == MatchPlaybackState.HalfTime)
            {
                controller.ContinueAfterHalfTime();
                controller.Pause();
            }
            else if (savedState == MatchPlaybackState.Paused && controller.State == MatchPlaybackState.Running)
                controller.Pause();
            controller.SetSpeed(SpeedMultiplier);
            controller.RestoreClockProgress(MinuteProgress);
            return controller;
        }

        private void ApplyDecisionsAtMinute(LiveMatchController controller, ref int index, int minute)
        {
            while (index < Decisions.Length && Decisions[index].Minute == minute)
            {
                DecisionData item = Decisions[index++];
                bool home = item.HomeTeam;
                switch ((LiveMatchDecisionKind)item.Kind)
                {
                    case LiveMatchDecisionKind.Tactics:
                        controller.ChangeTactics(home, item.Tactics.Restore());
                        break;
                    case LiveMatchDecisionKind.Substitution:
                        controller.QueueSubstitution(home, item.PlayerOffId, item.PlayerOnId);
                        break;
                    case LiveMatchDecisionKind.Instruction:
                        controller.ChangePlayerInstruction(home, item.Instruction.Restore());
                        break;
                    default:
                        throw new FormatException("Unknown live-match decision type.");
                }
            }
        }

        private static string CreateFallbackMatchId(string homeClubId, string awayClubId,
            int seasonNumber, DateTime matchDate, int seed) =>
            homeClubId + "_" + awayClubId + "_" + seasonNumber + "_" +
            matchDate.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + "_" + seed;

        private static MatchLineup RestoreLineup(Club club, ClubTeamType team, string[] starters,
            string[] bench, PlannedSubstitutionData[] substitutions, FormationData formation,
            InstructionData[] instructions) =>
            new MatchLineup(club, team, starters, bench,
                substitutions.Select(item => item.Restore()), formation.Restore(),
                instructions.Select(item => item.Restore()));

        private static void ValidateUniquePlayers(string[] starters, string[] bench)
        {
            if (starters.Concat(bench).Any(string.IsNullOrWhiteSpace) ||
                starters.Concat(bench).Distinct(StringComparer.Ordinal).Count() != starters.Length + bench.Length)
                throw new FormatException("Saved live-match lineups contain empty or duplicate player IDs.");
        }

        [Serializable]
        public sealed class FormationData
        {
            public string Name; public int Defenders, Midfielders, Forwards;
            public static FormationData Capture(MatchFormation value) => new FormationData
            { Name = value.Name, Defenders = value.Defenders, Midfielders = value.Midfielders, Forwards = value.Forwards };
            public void Validate() { new MatchFormation(Name, Defenders, Midfielders, Forwards); }
            public MatchFormation Restore() { Validate(); return new MatchFormation(Name, Defenders, Midfielders, Forwards); }
        }

        [Serializable]
        public sealed class TacticsData
        {
            public int Pressing, Tempo, Width, DefensiveLine, Mentality;
            public static TacticsData Capture(MatchTactics value) => new TacticsData
            { Pressing = value.Pressing, Tempo = value.Tempo, Width = value.Width, DefensiveLine = value.DefensiveLine, Mentality = value.Mentality };
            public void Validate() { new MatchTactics(Pressing, Tempo, Width, DefensiveLine, Mentality); }
            public MatchTactics Restore() { Validate(); return new MatchTactics(Pressing, Tempo, Width, DefensiveLine, Mentality); }
        }

        [Serializable]
        public sealed class PlannedSubstitutionData
        {
            public int Minute; public string PlayerOffId, PlayerOnId;
            public static PlannedSubstitutionData Capture(PlannedSubstitution value) => new PlannedSubstitutionData
            { Minute = value.Minute, PlayerOffId = value.PlayerOffId, PlayerOnId = value.PlayerOnId };
            public void Validate() { new PlannedSubstitution(Minute, PlayerOffId, PlayerOnId); }
            public PlannedSubstitution Restore() { Validate(); return new PlannedSubstitution(Minute, PlayerOffId, PlayerOnId); }
        }

        [Serializable]
        public sealed class InstructionData
        {
            public string PlayerId; public int Role, Focus;
            public static InstructionData Capture(MatchPlayerInstruction value) => new InstructionData
            { PlayerId = value.PlayerId, Role = (int)value.Role, Focus = (int)value.Focus };
            public void Validate()
            {
                if (string.IsNullOrWhiteSpace(PlayerId) || !Enum.IsDefined(typeof(MatchPlayerRole), Role) ||
                    !Enum.IsDefined(typeof(MatchPlayerFocus), Focus))
                    throw new FormatException("Saved player instruction is invalid.");
            }
            public MatchPlayerInstruction Restore() { Validate(); return new MatchPlayerInstruction(PlayerId, (MatchPlayerRole)Role, (MatchPlayerFocus)Focus); }
        }

        [Serializable]
        public sealed class DecisionData
        {
            public int Minute, Kind; public bool HomeTeam; public string PlayerOffId, PlayerOnId;
            public TacticsData Tactics; public InstructionData Instruction;
            public static DecisionData Capture(LiveMatchDecisionData value) => new DecisionData
            {
                Minute = value.Minute, Kind = (int)value.Kind, HomeTeam = value.HomeTeam,
                PlayerOffId = value.PlayerOffId, PlayerOnId = value.PlayerOnId,
                Tactics = value.Tactics == null ? null : TacticsData.Capture(value.Tactics),
                Instruction = value.Instruction == null ? null : InstructionData.Capture(value.Instruction)
            };
            public void Validate()
            {
                if (Minute < 0 || !Enum.IsDefined(typeof(LiveMatchDecisionKind), Kind))
                    throw new FormatException("Saved manager decision is invalid.");
                switch ((LiveMatchDecisionKind)Kind)
                {
                    case LiveMatchDecisionKind.Tactics: if (Tactics == null) throw new FormatException("Tactical decision is missing its tactics."); Tactics.Validate(); break;
                    case LiveMatchDecisionKind.Substitution: if (string.IsNullOrWhiteSpace(PlayerOffId) || string.IsNullOrWhiteSpace(PlayerOnId)) throw new FormatException("Substitution decision is incomplete."); break;
                    case LiveMatchDecisionKind.Instruction: if (Instruction == null) throw new FormatException("Instruction decision is missing its instruction."); Instruction.Validate(); break;
                }
            }
        }
    }

    public enum LiveMatchDecisionKind { Tactics, Substitution, Instruction }

    public sealed class LiveMatchDecisionData
    {
        public int Minute { get; private set; }
        public bool HomeTeam { get; private set; }
        public LiveMatchDecisionKind Kind { get; private set; }
        public string PlayerOffId { get; private set; }
        public string PlayerOnId { get; private set; }
        public MatchTactics Tactics { get; private set; }
        public MatchPlayerInstruction Instruction { get; private set; }
        private LiveMatchDecisionData() { }
        public static LiveMatchDecisionData ForTactics(int minute, bool home, MatchTactics tactics) =>
            new LiveMatchDecisionData { Minute = minute, HomeTeam = home, Kind = LiveMatchDecisionKind.Tactics, Tactics = tactics };
        public static LiveMatchDecisionData ForSubstitution(int minute, bool home, string offId, string onId) =>
            new LiveMatchDecisionData { Minute = minute, HomeTeam = home, Kind = LiveMatchDecisionKind.Substitution, PlayerOffId = offId, PlayerOnId = onId };
        public static LiveMatchDecisionData ForInstruction(int minute, bool home, MatchPlayerInstruction instruction) =>
            new LiveMatchDecisionData { Minute = minute, HomeTeam = home, Kind = LiveMatchDecisionKind.Instruction, Instruction = instruction };
    }
}
