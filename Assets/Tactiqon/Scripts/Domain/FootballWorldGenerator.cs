using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;

namespace Tactiqon.Domain
{
    /// <summary>Generated football world plus active-player, free-agent and retired-player registries.</summary>
    public sealed class GeneratedFootballWorld
    {
        private readonly Dictionary<string, Club> _clubs;
        private readonly Dictionary<string, Player> _players = new Dictionary<string, Player>(StringComparer.Ordinal);
        private readonly Dictionary<string, Player> _freeAgents = new Dictionary<string, Player>(StringComparer.Ordinal);
        private readonly Dictionary<string, Player> _retiredPlayers = new Dictionary<string, Player>(StringComparer.Ordinal);
        private readonly HashSet<int> _processedSeasons = new HashSet<int>();

        public FootballWorld World { get; }
        public IReadOnlyDictionary<string, Club> Clubs => _clubs;
        public IReadOnlyDictionary<string, Player> Players => _players;
        public IReadOnlyDictionary<string, Player> FreeAgents => _freeAgents;
        public IReadOnlyDictionary<string, Player> RetiredPlayers => _retiredPlayers;
        public int Seed { get; }
        public int ClubCount => _clubs.Count;
        public int PlayerCount => _players.Count + _retiredPlayers.Count;
        public int ActivePlayerCount => _players.Count;
        public int RetiredPlayerCount => _retiredPlayers.Count;

        internal GeneratedFootballWorld(FootballWorld world, Dictionary<string, Club> clubs, int seed)
        {
            World = world ?? throw new ArgumentNullException(nameof(world));
            _clubs = clubs ?? throw new ArgumentNullException(nameof(clubs));
            Seed = seed;
            foreach (Club club in _clubs.Values)
                foreach (Player player in club.Squads.GetAllPlayers())
                    RegisterAcademyPlayer(player);
        }

        public bool TryGetClub(string clubId, out Club club)
        {
            return _clubs.TryGetValue(clubId, out club);
        }

        public bool IsSeasonProcessed(int seasonNumber)
        {
            return _processedSeasons.Contains(seasonNumber);
        }

        internal void MarkSeasonProcessed(int seasonNumber)
        {
            if (!_processedSeasons.Add(seasonNumber))
                throw new InvalidOperationException("This world season has already been processed.");
        }

        internal void RegisterAcademyPlayer(Player player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (!player.IsActive) throw new InvalidOperationException("A retired player cannot enter the active player registry.");
            if (_players.ContainsKey(player.Id) || _retiredPlayers.ContainsKey(player.Id))
                throw new InvalidOperationException("Player ID is already registered in this world: " + player.Id);
            _players.Add(player.Id, player);
        }

        internal void RegisterFreeAgent(Player player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (!player.IsActive) throw new InvalidOperationException("A retired player cannot become a free agent.");
            if (!_players.ContainsKey(player.Id))
                throw new InvalidOperationException("Released player is missing from the world registry: " + player.Id);
            _freeAgents[player.Id] = player;
        }

        internal void ArchiveRetiredPlayer(Player player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (player.IsActive) throw new InvalidOperationException("Only retired players can enter the career archive.");
            _players.Remove(player.Id);
            _freeAgents.Remove(player.Id);
            _retiredPlayers[player.Id] = player;
        }
    }
}