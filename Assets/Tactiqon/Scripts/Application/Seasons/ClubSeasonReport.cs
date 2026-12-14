using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Players;

namespace Tactiqon.Application.Seasons
{
    public sealed class ClubSeasonReport
    {
        public string ClubId { get; }
        public int PlayersDeveloped { get; }
        public int PlayersPromoted { get; }
        public int PlayersReleased { get; }
        public IReadOnlyList<Player> RetiredPlayers { get; }
        public IReadOnlyList<Player> ReleasedPlayers { get; }
        public IReadOnlyList<Player> NewAcademyPlayers { get; }
        public IReadOnlyList<PlayerSeasonSatisfactionResult> PlayerSatisfaction { get; }
        public int PlayersSatisfiedWithPlayingTime => PlayerSatisfaction.Count(item => item.MoraleChange > 0);
        public int PlayersFrustratedWithPlayingTime => PlayerSatisfaction.Count(item => item.MoraleChange < 0);

        internal ClubSeasonReport(string clubId, int developed, int promoted, int released,
            List<Player> retired, List<Player> releasedPlayers, List<Player> newAcademyPlayers,
            IReadOnlyList<PlayerSeasonSatisfactionResult> playerSatisfaction)
        {
            ClubId = clubId;
            PlayersDeveloped = developed;
            PlayersPromoted = promoted;
            PlayersReleased = released;
            RetiredPlayers = retired.AsReadOnly();
            ReleasedPlayers = releasedPlayers.AsReadOnly();
            NewAcademyPlayers = newAcademyPlayers.AsReadOnly();
            PlayerSatisfaction = playerSatisfaction ?? throw new System.ArgumentNullException(nameof(playerSatisfaction));
        }
    }
}