using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;

namespace Tactiqon.Application.Seasons
{
    /// <summary>Applies mandatory age-group progression and sensible promotion routes.</summary>
    public static class AcademyProgressionPolicy
    {
        public static bool Apply(Club club, Player player, ClubTeamType currentTeam)
        {
            if (club == null || player == null) return false;
            if (currentTeam == ClubTeamType.U15 && player.Age >= 16)
            {
                if (club.Squads.GetPlayers(ClubTeamType.U19).Count >= 25)
                {
                    // Keeping a 16+ player in U15 would violate the squad's age rules
                    // and make the next save impossible to restore. Release instead.
                    club.Squads.RemovePlayer(player.Id);
                    return true;
                }

                club.Squads.MovePlayer(player.Id, ClubTeamType.U19);
                return true;
            }

            if (currentTeam == ClubTeamType.U19 && player.Age >= 20)
            {
                if (club.Squads.IsBTeamUnlocked && club.Squads.GetPlayers(ClubTeamType.BTeam).Count < 25)
                    club.Squads.MovePlayer(player.Id, ClubTeamType.BTeam);
                else if (club.Squads.GetPlayers(ClubTeamType.FirstTeam).Count < 28)
                    club.Squads.MovePlayer(player.Id, ClubTeamType.FirstTeam);
                else
                {
                    // A player who has aged out of U19 must not remain registered
                    // in an age group they are no longer eligible to play in.
                    club.Squads.RemovePlayer(player.Id);
                }

                return true;
            }

            return false;
        }
    }
}