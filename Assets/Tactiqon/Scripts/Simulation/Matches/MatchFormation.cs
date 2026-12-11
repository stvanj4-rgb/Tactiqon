using System;
namespace Tactiqon.Simulation.Matches
{
    public sealed class MatchFormation
    {
        public string Name { get; }
        public int Defenders { get; }
        public int Midfielders { get; }
        public int Forwards { get; }
        public int OutfieldPlayers => Defenders + Midfielders + Forwards;
        public MatchFormation(string name, int defenders, int midfielders, int forwards)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Formation name is required.", nameof(name));
            if (defenders < 2 || defenders > 5) throw new ArgumentOutOfRangeException(nameof(defenders));
            if (midfielders < 2 || midfielders > 6) throw new ArgumentOutOfRangeException(nameof(midfielders));
            if (forwards < 1 || forwards > 4) throw new ArgumentOutOfRangeException(nameof(forwards));
            if (defenders + midfielders + forwards != 10) throw new ArgumentException("A formation must contain exactly ten outfield players.");
            Name = name; Defenders = defenders; Midfielders = midfielders; Forwards = forwards;
        }
        public static MatchFormation Create433() => new MatchFormation("4-3-3", 4, 3, 3);
        public static MatchFormation Create4231() => new MatchFormation("4-2-3-1", 4, 5, 1);
        public static MatchFormation Create442() => new MatchFormation("4-4-2", 4, 4, 2);
        public static MatchFormation Create352() => new MatchFormation("3-5-2", 3, 5, 2);
        public static MatchFormation Create343() => new MatchFormation("3-4-3", 3, 4, 3);
        public static MatchFormation Create541() => new MatchFormation("5-4-1", 5, 4, 1);
    }
}