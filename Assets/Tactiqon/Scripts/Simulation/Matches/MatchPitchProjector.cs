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
            var players = new List<MatchPitchPlayerState>();
            var homeActive = homeActiveIds == null ? new HashSet<string>(home.StartingEleven.Select(p => p.Id)) : new HashSet<string>(homeActiveIds);
            var awayActive = awayActiveIds == null ? new HashSet<string>(away.StartingEleven.Select(p => p.Id)) : new HashSet<string>(awayActiveIds);
            AddTeam(players, home, true, homeActive, minute, homeInstructions);
            AddTeam(players, away, false, awayActive, minute, awayInstructions);

            MatchEvent latest = (events ?? Enumerable.Empty<MatchEvent>())
                .Where(e => e.Minute <= minute &&
                    (e.Type == MatchEventType.Shot || e.Type == MatchEventType.Goal || e.Type == MatchEventType.Save ||
                     e.Type == MatchEventType.Corner || e.Type == MatchEventType.KeyPass || e.Type == MatchEventType.Tackle))
                .OrderByDescending(e => e.Minute)
                .FirstOrDefault();

            bool homePossession = latest == null || (homeClubId != null && latest.TeamId == homeClubId) ||
                (homeClubId == null && (latest.TeamId == null || latest.TeamId != awayClubId));
            float x = latest == null ? 0.5f : (homePossession ? 0.68f : 0.32f);
            x += (float)Math.Sin(minute * 0.19) * 0.045f;
            float y = latest == null ? 0.5f : 0.25f + ((latest.Minute * 17) % 50) / 100f;
            y += (float)Math.Cos(minute * 0.23) * 0.055f;

            return new MatchPitchFrame(minute, new MatchPitchPoint(x, y), players,
                null, latest?.Type, latest == null ? (int?)null : latest.Minute);
        }

        private static void AddTeam(List<MatchPitchPlayerState> output, MatchLineup lineup, bool home, HashSet<string> active, int minute,
            IEnumerable<MatchPlayerInstruction> liveInstructions)
        {
            var instructions = lineup.Instructions.ToDictionary(i => i.PlayerId, i => i);
            if (liveInstructions != null)
                foreach (var item in liveInstructions) instructions[item.PlayerId] = item;

            var starters = lineup.StartingEleven;
            int defenders = Math.Max(2, lineup.Formation.Defenders);
            int midfielders = Math.Max(2, lineup.Formation.Midfielders);
            int forwards = Math.Max(1, lineup.Formation.Forwards);
            for (int i = 0; i < starters.Count; i++)
            {
                Player player = starters[i];
                MatchPlayerRole role = instructions.TryGetValue(player.Id, out var instruction) ? instruction.Role : InferRole(player);
                MatchPlayerFocus focus = instructions.TryGetValue(player.Id, out instruction) ? instruction.Focus : MatchPlayerFocus.Balanced;
                float x = home ? 0.12f : 0.88f;
                float y = 0.5f;
                if (i == 0 || role == MatchPlayerRole.Goalkeeper) { x = home ? 0.055f : 0.945f; y = 0.5f; }
                else
                {
                    int line = i <= defenders ? 0 : i <= defenders + midfielders ? 1 : 2;
                    int slot = line == 0 ? i - 1 : line == 1 ? i - defenders - 1 : i - defenders - midfielders - 1;
                    int count = line == 0 ? defenders : line == 1 ? midfielders : forwards;
                    float depth = line == 0 ? 0.18f : line == 1 ? 0.36f : 0.58f;
                    x = home ? depth : 1f - depth;
                    y = (slot + 1f) / (count + 1f);
                }
                float direction = home ? 1f : -1f;
                x += direction * (float)Math.Sin(minute * 0.11 + i * 0.83) * 0.018f;
                y += (float)Math.Cos(minute * 0.13 + i * 1.17) * 0.014f;
                output.Add(new MatchPitchPlayerState(player.Id, player.FullName, home, active.Contains(player.Id),
                    new MatchPitchPoint(x, y), role, focus));
            }

            foreach (Player player in lineup.Bench)
            {
                bool onPitch = active.Contains(player.Id);
                MatchPitchPoint position = onPitch
                    ? new MatchPitchPoint(home ? 0.34f : 0.66f, 0.5f)
                    : new MatchPitchPoint(home ? 0.02f : 0.98f, 0.04f);
                output.Add(new MatchPitchPlayerState(player.Id, player.FullName, home, onPitch,
                    position, InferRole(player), MatchPlayerFocus.Balanced));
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