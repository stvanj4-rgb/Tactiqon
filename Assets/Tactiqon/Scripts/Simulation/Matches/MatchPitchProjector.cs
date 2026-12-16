using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Players;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>Projects selected lineups and match events into a deterministic 2D top-down pitch.</summary>
    public static class MatchPitchProjector
    {
        public static MatchPitchFrame CreateFrame(MatchLineup home, MatchLineup away,
            int minute, IEnumerable<MatchEvent> events, IEnumerable<string> homeActiveIds = null,
            IEnumerable<string> awayActiveIds = null, string homeClubId = null, string awayClubId = null,
            IEnumerable<MatchPlayerInstruction> homeInstructions = null, IEnumerable<MatchPlayerInstruction> awayInstructions = null)
        {
            if (home == null || away == null) throw new ArgumentNullException("Both lineups are required.");

            MatchEvent[] visibleEvents = (events ?? Enumerable.Empty<MatchEvent>())
                .Where(e => e.Minute <= minute &&
                    (e.Type == MatchEventType.Shot || e.Type == MatchEventType.Goal || e.Type == MatchEventType.Save ||
                     e.Type == MatchEventType.Corner || e.Type == MatchEventType.KeyPass ||
                     e.Type == MatchEventType.Tackle || e.Type == MatchEventType.PossessionChange))
                .OrderByDescending(e => e.Minute)
                .ThenByDescending(e => e.Type == MatchEventType.PossessionChange ? 1 : 0)
                .ToArray();
            MatchEvent latest = visibleEvents.FirstOrDefault();
            MatchEvent latestAttackingAction = visibleEvents.FirstOrDefault(e =>
                e.Type == MatchEventType.Shot || e.Type == MatchEventType.Goal ||
                e.Type == MatchEventType.Corner || e.Type == MatchEventType.KeyPass);
            MatchEvent latestPossessionChange = visibleEvents.FirstOrDefault(e =>
                e.Type == MatchEventType.PossessionChange);
            int actionAge = latestAttackingAction == null ? int.MaxValue : minute - latestAttackingAction.Minute;
            int possessionAge = latestPossessionChange == null
                ? 0 : Math.Max(0, minute - latestPossessionChange.Minute);
            float actionStrength = actionAge <= 4 ? 1f - actionAge / 5f : 0f;
            float possessionStrength = latestPossessionChange == null
                ? 0f : Clamp(0.20f + possessionAge * 0.12f, 0f, 1f);
            float phaseStrength = Math.Max(actionStrength, possessionStrength);
            MatchEvent phaseEvent = latestPossessionChange;
            if (latestAttackingAction != null &&
                (latestPossessionChange == null ||
                 latestAttackingAction.Minute >= latestPossessionChange.Minute))
                phaseEvent = latestAttackingAction;
            bool homeAttackingPhase = phaseStrength > 0f && phaseEvent != null && phaseEvent.TeamId != null &&
                (homeClubId != null ? phaseEvent.TeamId == homeClubId :
                    (awayClubId == null || phaseEvent.TeamId != awayClubId));
            bool awayAttackingPhase = phaseStrength > 0f && phaseEvent != null && phaseEvent.TeamId != null &&
                awayClubId != null && phaseEvent.TeamId == awayClubId;

            bool homePossession = latest == null || (homeClubId != null && latest.TeamId == homeClubId) ||
                (homeClubId == null && (latest.TeamId == null || latest.TeamId != awayClubId));
            MatchEvent ballEvent = latestAttackingAction != null &&
                (latestPossessionChange == null ||
                 latestAttackingAction.Minute >= latestPossessionChange.Minute)
                ? latestAttackingAction : latestPossessionChange ?? latest;
            bool ballHomePossession = ballEvent == null || ballEvent.TeamId == null
                ? homePossession
                : homeClubId != null ? ballEvent.TeamId == homeClubId
                : awayClubId == null || ballEvent.TeamId != awayClubId;
            float direction = ballHomePossession ? 1f : -1f;
            float ballX = 0.5f;
            if (ballEvent != null)
            {
                if (ballEvent.Type == MatchEventType.PossessionChange)
                    ballX = (ballHomePossession ? 0.40f : 0.60f) +
                        direction * Math.Min(0.18f, possessionAge * 0.035f);
                else if (ballEvent.Type == MatchEventType.KeyPass)
                    ballX = (ballHomePossession ? 0.72f : 0.28f) +
                        direction * Math.Min(0.10f, actionAge * 0.025f);
                else if (ballEvent.Type == MatchEventType.Shot || ballEvent.Type == MatchEventType.Goal ||
                         ballEvent.Type == MatchEventType.Corner)
                    ballX = ballHomePossession ? 0.88f : 0.12f;
                else
                    ballX = ballHomePossession ? 0.43f : 0.57f;
            }
            float ballY = ballEvent == null ? 0.5f : 0.25f + ((ballEvent.Minute * 17) % 50) / 100f;

            var players = new List<MatchPitchPlayerState>();
            var homeActive = homeActiveIds == null
                ? new HashSet<string>(home.StartingEleven.Select(p => p.Id))
                : new HashSet<string>(homeActiveIds);
            var awayActive = awayActiveIds == null
                ? new HashSet<string>(away.StartingEleven.Select(p => p.Id))
                : new HashSet<string>(awayActiveIds);

            AddTeam(players, home, true, homeActive, minute, homeInstructions,
                homeAttackingPhase, awayAttackingPhase, phaseStrength);
            AddTeam(players, away, false, awayActive, minute, awayInstructions,
                awayAttackingPhase, homeAttackingPhase, phaseStrength);

            MatchEvent presentationEvent = visibleEvents.FirstOrDefault(e =>
                e.Type == MatchEventType.Goal || e.Type == MatchEventType.Shot ||
                e.Type == MatchEventType.Save || e.Type == MatchEventType.Corner ||
                e.Type == MatchEventType.KeyPass || e.Type == MatchEventType.Tackle) ?? latest;

            return new MatchPitchFrame(minute, new MatchPitchPoint(ballX, ballY), players,
                null, presentationEvent?.Type,
                presentationEvent == null ? (int?)null : presentationEvent.Minute);
        }

        private static void AddTeam(List<MatchPitchPlayerState> output, MatchLineup lineup, bool home,
            HashSet<string> active, int minute, IEnumerable<MatchPlayerInstruction> liveInstructions,
            bool attackingPhase, bool defendingPhase, float phaseStrength)
        {
            var instructions = lineup.Instructions.ToDictionary(i => i.PlayerId, i => i);
            if (liveInstructions != null)
                foreach (var item in liveInstructions) instructions[item.PlayerId] = item;

            var roleAssignments = new List<Tuple<Player, MatchPlayerRole, MatchPlayerFocus>>();
            foreach (Player player in lineup.StartingEleven)
            {
                MatchPlayerInstruction instruction;
                MatchPlayerRole role = instructions.TryGetValue(player.Id, out instruction)
                    ? instruction.Role : InferRole(player);
                MatchPlayerFocus focus = instruction == null
                    ? MatchPlayerFocus.Balanced : instruction.Focus;
                roleAssignments.Add(Tuple.Create(player, role, focus));
            }

            foreach (var assignment in roleAssignments)
            {
                Player player = assignment.Item1;
                MatchPlayerRole role = assignment.Item2;
                MatchPlayerFocus focus = assignment.Item3;
                int slot = roleAssignments.Count(item => item.Item2 == role &&
                    roleAssignments.IndexOf(item) < roleAssignments.IndexOf(assignment));
                int count = roleAssignments.Count(item => item.Item2 == role);

                float depth = GetRoleDepth(role);
                float direction = home ? 1f : -1f;
                float focusShift = GetFocusShift(focus);
                int playerIndex = roleAssignments.IndexOf(assignment);
                float x = (home ? depth : 1f - depth) + direction * focusShift;
                float y = GetRoleLane(role, slot, count);
                if (attackingPhase)
                {
                    x += direction * GetAttackPush(role) * phaseStrength;
                    float width = role == MatchPlayerRole.Winger ? 1.16f : 1.04f;
                    y = 0.5f + (y - 0.5f) * (1f + (width - 1f) * phaseStrength);
                }
                else if (defendingPhase)
                {
                    x -= direction * GetDefensiveRetreat(role) * phaseStrength;
                    y = 0.5f + (y - 0.5f) * (1f - 0.16f * phaseStrength);
                }
                x += direction * (float)Math.Sin(minute * 0.11 + playerIndex * 0.83) * 0.012f;
                y += (float)Math.Cos(minute * 0.13 + playerIndex * 1.17) * 0.01f;
                x = Clamp(x, 0.035f, 0.965f);
                y = Clamp(y, 0.07f, 0.93f);

                output.Add(new MatchPitchPlayerState(player.Id, player.FullName, home, active.Contains(player.Id),
                    new MatchPitchPoint(x, y), role, focus));
            }

            foreach (Player player in lineup.Bench)
            {
                bool onPitch = active.Contains(player.Id);
                MatchPlayerRole role = InferRole(player);
                float depth = GetRoleDepth(role);
                MatchPitchPoint position = onPitch
                    ? new MatchPitchPoint(home ? depth : 1f - depth, GetRoleLane(role, 0, 1))
                    : new MatchPitchPoint(home ? 0.02f : 0.98f, 0.04f);
                output.Add(new MatchPitchPlayerState(player.Id, player.FullName, home, onPitch,
                    position, role, MatchPlayerFocus.Balanced));
            }
        }

        private static float GetAttackPush(MatchPlayerRole role)
        {
            switch (role)
            {
                case MatchPlayerRole.Striker: return 0.075f;
                case MatchPlayerRole.Winger: return 0.065f;
                case MatchPlayerRole.AttackingMidfielder: return 0.05f;
                case MatchPlayerRole.CentralMidfielder: return 0.027f;
                case MatchPlayerRole.FullBack: return 0.018f;
                case MatchPlayerRole.DefensiveMidfielder: return 0.012f;
                default: return 0.004f;
            }
        }

        private static float GetDefensiveRetreat(MatchPlayerRole role)
        {
            switch (role)
            {
                case MatchPlayerRole.CentreBack: return 0.045f;
                case MatchPlayerRole.FullBack: return 0.04f;
                case MatchPlayerRole.DefensiveMidfielder: return 0.032f;
                case MatchPlayerRole.CentralMidfielder: return 0.02f;
                case MatchPlayerRole.AttackingMidfielder: return 0.012f;
                default: return 0.006f;
            }
        }

        private static float Clamp(float value, float min, float max)
        {
            return value < min ? min : value > max ? max : value;
        }

        private static float GetRoleDepth(MatchPlayerRole role)
        {
            switch (role)
            {
                case MatchPlayerRole.Goalkeeper: return 0.055f;
                case MatchPlayerRole.CentreBack: return 0.16f;
                case MatchPlayerRole.FullBack: return 0.22f;
                case MatchPlayerRole.DefensiveMidfielder: return 0.30f;
                case MatchPlayerRole.CentralMidfielder: return 0.40f;
                case MatchPlayerRole.AttackingMidfielder: return 0.49f;
                case MatchPlayerRole.Winger: return 0.59f;
                case MatchPlayerRole.Striker: return 0.66f;
                default: return 0.40f;
            }
        }

        private static float GetRoleLane(MatchPlayerRole role, int slot, int count)
        {
            if (role == MatchPlayerRole.Goalkeeper) return 0.5f;
            if (role == MatchPlayerRole.Winger)
                return count <= 1 ? 0.5f : (slot == 0 ? 0.12f : slot == count - 1 ? 0.88f : (slot + 1f) / (count + 1f));
            return (slot + 1f) / (count + 1f);
        }

        private static float GetFocusShift(MatchPlayerFocus focus)
        {
            switch (focus)
            {
                case MatchPlayerFocus.Attack: return 0.055f;
                case MatchPlayerFocus.Defend: return -0.045f;
                case MatchPlayerFocus.Press: return 0.03f;
                case MatchPlayerFocus.Roam: return 0.018f;
                default: return 0f;
            }
        }

        private static MatchPlayerRole InferRole(Player p)
        {
            string s = p.PrimaryPosition ?? "";
            if (s.IndexOf("Goalkeeper", StringComparison.OrdinalIgnoreCase) >= 0) return MatchPlayerRole.Goalkeeper;
            if (s.IndexOf("Centre Back", StringComparison.OrdinalIgnoreCase) >= 0) return MatchPlayerRole.CentreBack;
            if (s.IndexOf("Back", StringComparison.OrdinalIgnoreCase) >= 0) return MatchPlayerRole.FullBack;
            if (s.IndexOf("Defensive Midfielder", StringComparison.OrdinalIgnoreCase) >= 0) return MatchPlayerRole.DefensiveMidfielder;
            if (s.IndexOf("Attacking Midfielder", StringComparison.OrdinalIgnoreCase) >= 0) return MatchPlayerRole.AttackingMidfielder;
            if (s.IndexOf("Midfielder", StringComparison.OrdinalIgnoreCase) >= 0) return MatchPlayerRole.CentralMidfielder;
            if (s.IndexOf("Winger", StringComparison.OrdinalIgnoreCase) >= 0) return MatchPlayerRole.Winger;
            return MatchPlayerRole.Striker;
        }
    }
}