using System;
namespace Tactiqon.Simulation.Matches
{
    public enum MatchPlayerFocus { Balanced, Attack, Defend, HoldPosition, Roam, Press }
    public enum MatchPlayerRole { Goalkeeper, CentreBack, FullBack, DefensiveMidfielder, CentralMidfielder, AttackingMidfielder, Winger, Striker }
    public sealed class MatchPlayerInstruction
    {
        public string PlayerId { get; }
        public MatchPlayerRole Role { get; }
        public MatchPlayerFocus Focus { get; }
        public MatchPlayerInstruction(string playerId, MatchPlayerRole role, MatchPlayerFocus focus = MatchPlayerFocus.Balanced)
        {
            if (string.IsNullOrWhiteSpace(playerId)) throw new ArgumentException("Player id is required.", nameof(playerId));
            PlayerId = playerId; Role = role; Focus = focus;
        }
    }
}