using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Application.Seasons;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;

namespace Tactiqon.Application.Transfers
{
    public enum PlayerClubRequestType
    {
        MorePlayingTime,
        HigherSquadRole,
        Transfer
    }

    public enum PlayerClubRequestStatus
    {
        Pending,
        Rejected,
        Accepted,
        PromiseActive,
        Fulfilled,
        Broken
    }

    public enum PlayerClubRequestResponse
    {
        Reject,
        PromiseMoreMinutes,
        PromiseHigherRole,
        ApproveTransfer
    }

    /// <summary>A persistent player request or a promise made by club management.</summary>
    public sealed class PlayerClubRequest
    {
        public string Id { get; }
        public string PlayerId { get; }
        public string ClubId { get; }
        public PlayerClubRequestType Type { get; }
        public PlayerClubRequestStatus Status { get; private set; }
        public DateTime RequestedOn { get; }
        public DateTime? PromiseDeadline { get; private set; }
        public int BaselineMinutes { get; private set; }
        public int TargetMinutes { get; private set; }
        public int PromiseSeasonNumber { get; private set; }
        public PlayerSquadRole RequestedRole { get; }
        public PlayerSquadRole? PromisedRole { get; private set; }

        internal PlayerClubRequest(string id, string playerId, string clubId,
            PlayerClubRequestType type, DateTime requestedOn,
            PlayerSquadRole requestedRole, PlayerClubRequestStatus status,
            DateTime? promiseDeadline, int baselineMinutes, int targetMinutes,
            PlayerSquadRole? promisedRole = null, int promiseSeasonNumber = 0)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(playerId) ||
                string.IsNullOrWhiteSpace(clubId))
                throw new ArgumentException("Player request identity is required.");
            if (!Enum.IsDefined(typeof(PlayerClubRequestType), type) ||
                !Enum.IsDefined(typeof(PlayerClubRequestStatus), status) ||
                !Enum.IsDefined(typeof(PlayerSquadRole), requestedRole))
                throw new ArgumentOutOfRangeException(nameof(type));
            if (baselineMinutes < 0 || targetMinutes < 0)
                throw new ArgumentOutOfRangeException(nameof(baselineMinutes));
            Id = id;
            PlayerId = playerId;
            ClubId = clubId;
            Type = type;
            RequestedOn = requestedOn.Date;
            RequestedRole = requestedRole;
            Status = status;
            PromiseDeadline = promiseDeadline.HasValue ? promiseDeadline.Value.Date : (DateTime?)null;
            BaselineMinutes = baselineMinutes;
            TargetMinutes = targetMinutes;
            PromisedRole = promisedRole;
            PromiseSeasonNumber = promiseSeasonNumber;
        }

        internal void Reject()
        {
            EnsurePending();
            Status = PlayerClubRequestStatus.Rejected;
        }

        internal void ApproveTransfer()
        {
            EnsurePending();
            if (Type != PlayerClubRequestType.Transfer)
                throw new InvalidOperationException("Only a transfer request can be approved as a departure.");
            Status = PlayerClubRequestStatus.Accepted;
        }

        internal void Promise(DateTime deadline, int baselineMinutes, int targetMinutes,
            int seasonNumber, PlayerSquadRole? promisedRole = null)
        {
            EnsurePending();
            if (Type == PlayerClubRequestType.Transfer)
                throw new InvalidOperationException("A transfer request cannot be answered with a development promise.");
            if (deadline.Date <= RequestedOn || baselineMinutes < 0 || seasonNumber < 1 ||
                (Type == PlayerClubRequestType.MorePlayingTime &&
                    (targetMinutes <= baselineMinutes || promisedRole.HasValue)) ||
                (Type == PlayerClubRequestType.HigherSquadRole &&
                    (!promisedRole.HasValue || (int)promisedRole.Value >= (int)RequestedRole)))
                throw new ArgumentException("The promise does not match the player's request.");
            PromiseDeadline = deadline.Date;
            BaselineMinutes = baselineMinutes;
            TargetMinutes = targetMinutes;
            PromisedRole = promisedRole;
            PromiseSeasonNumber = seasonNumber;
            Status = PlayerClubRequestStatus.PromiseActive;
        }

        internal void Complete(bool fulfilled)
        {
            if (Status != PlayerClubRequestStatus.PromiseActive)
                throw new InvalidOperationException("Only an active promise can be completed.");
            Status = fulfilled ? PlayerClubRequestStatus.Fulfilled : PlayerClubRequestStatus.Broken;
        }

        private void EnsurePending()
        {
            if (Status != PlayerClubRequestStatus.Pending)
                throw new InvalidOperationException("This player request has already been answered.");
        }
    }

    /// <summary>
    /// Creates player requests from sustained dissatisfaction and tracks management promises.
    /// It never moves a player automatically; transfer approval only authorizes negotiations.
    /// </summary>
    public sealed partial class TransferMarket
    {
        private readonly Dictionary<string, PlayerClubRequest> _playerRequests =
            new Dictionary<string, PlayerClubRequest>(StringComparer.Ordinal);

        public IReadOnlyList<PlayerClubRequest> PlayerRequests =>
            _playerRequests.Values.OrderByDescending(item => item.RequestedOn)
                .ThenBy(item => item.Id, StringComparer.Ordinal).ToList().AsReadOnly();

        public bool HasApprovedTransferRequest(string playerId, DateTime date)
        {
            if (string.IsNullOrWhiteSpace(playerId))
                throw new ArgumentException("Player id is required.", nameof(playerId));
            string currentClubId = FindOwner(playerId)?.Id;
            return !string.IsNullOrWhiteSpace(currentClubId) &&
                _playerRequests.Values.Any(item => item.PlayerId == playerId &&
                    item.ClubId == currentClubId &&
                    item.Type == PlayerClubRequestType.Transfer &&
                    item.Status == PlayerClubRequestStatus.Accepted &&
                    date.Date >= item.RequestedOn &&
                    date.Date <= item.RequestedOn.AddDays(180));
        }

        public IReadOnlyList<PlayerClubRequest> ReviewPlayerRequests(DateTime date, string managedClubId = null)
        {
            ProcessPlayerRequestPromises(date);
            var generated = new List<PlayerClubRequest>();
            DateTime seasonStart = date.Month >= 7
                ? new DateTime(date.Year, 7, 1)
                : new DateTime(date.Year - 1, 7, 1);
            if (date.Date < seasonStart.AddDays(30))
                return generated.AsReadOnly();
            foreach (Club club in _world.Clubs.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
            foreach (Player player in club.Squads.GetAllPlayers().Where(item => item.IsActive)
                .OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                if (_playerRequests.Values.Any(item => item.ClubId == club.Id &&
                    item.RequestedOn > date.Date.AddDays(-30) && item.RequestedOn <= date.Date) ||
                    generated.Any(item => item.ClubId == club.Id))
                    continue;
                if (_playerRequests.Values.Any(item => item.PlayerId == player.Id &&
                    (item.Status == PlayerClubRequestStatus.Pending ||
                     item.Status == PlayerClubRequestStatus.PromiseActive)))
                    continue;
                if (_playerRequests.Values.Any(item => item.PlayerId == player.Id &&
                    item.RequestedOn > date.Date.AddDays(-120) && item.RequestedOn <= date.Date))
                    continue;

                PlayerTransferDesireAssessment desire = PlayerTransferDesireAssessment.Evaluate(club, player, date);
                PlayerClubRequestType? type = null;
                if (desire.IsLikelyToRequestTransfer)
                    type = PlayerClubRequestType.Transfer;
                else if (desire.SquadRole == PlayerSquadRole.Backup &&
                    player.MentalAttributes.Ambition >= 65 &&
                    player.Condition.Morale < 55 && desire.InterestScore >= 45)
                    type = PlayerClubRequestType.HigherSquadRole;
                else if (desire.SquadRole != PlayerSquadRole.Prospect &&
                    desire.ExpectedSeasonMinutes > 0 &&
                    desire.ActualSeasonMinutes * 100 / desire.ExpectedSeasonMinutes < 50 &&
                    desire.InterestScore >= 40)
                    type = PlayerClubRequestType.MorePlayingTime;

                if (!type.HasValue) continue;
                string id = "player_request_" + player.Id + "_" + date.ToString("yyyyMMdd");
                if (_playerRequests.ContainsKey(id)) continue;
                int season = player.CareerHistory.Seasons.Select(item => item.SeasonNumber)
                    .DefaultIfEmpty(1).Max();
                PlayerSquadExpectationAssessment expectation =
                    PlayerSquadExpectationEngine.Evaluate(club, player,
                        club.Squads.TryGetTeam(player.Id, out ClubTeamType team) ? team :
                            ClubTeamType.FirstTeam, season);
                var request = new PlayerClubRequest(id, player.Id, club.Id, type.Value,
                    date, expectation.Role, PlayerClubRequestStatus.Pending, null,
                    expectation.ActualSeasonMinutes, 0);
                _playerRequests.Add(id, request);
                generated.Add(request);
                if (!string.IsNullOrWhiteSpace(managedClubId) && club.Id != managedClubId)
                {
                    PlayerClubRequestResponse aiResponse = type.Value == PlayerClubRequestType.Transfer
                        ? (desire.InterestScore >= 85 ? PlayerClubRequestResponse.ApproveTransfer :
                            PlayerClubRequestResponse.Reject)
                        : type.Value == PlayerClubRequestType.HigherSquadRole
                            ? PlayerClubRequestResponse.PromiseHigherRole
                            : PlayerClubRequestResponse.PromiseMoreMinutes;
                    RespondToPlayerRequest(request.Id, aiResponse, date);
                }
            }
            return generated.AsReadOnly();
        }

        public void RespondToPlayerRequest(string requestId,
            PlayerClubRequestResponse response, DateTime date)
        {
            if (string.IsNullOrWhiteSpace(requestId))
                throw new ArgumentException("Request id is required.", nameof(requestId));
            if (!Enum.IsDefined(typeof(PlayerClubRequestResponse), response))
                throw new ArgumentOutOfRangeException(nameof(response));
            if (!_playerRequests.TryGetValue(requestId, out PlayerClubRequest request))
                throw new KeyNotFoundException("Player request not found: " + requestId);
            if (request.Status != PlayerClubRequestStatus.Pending)
                throw new InvalidOperationException("This player request has already been answered.");
            if (date.Date < request.RequestedOn)
                throw new ArgumentException("A request cannot be answered before it was made.", nameof(date));
            Player player = GetPlayer(request.PlayerId);
            switch (response)
            {
                case PlayerClubRequestResponse.Reject:
                    request.Reject();
                    player.Condition.AdjustMorale(-4);
                    GetClub(request.ClubId).Dynamics.AdjustManagementTrust(-3);
                    GetClub(request.ClubId).Dynamics.AdjustTeamMorale(-1);
                    break;
                case PlayerClubRequestResponse.ApproveTransfer:
                    request.ApproveTransfer();
                    GetClub(request.ClubId).Dynamics.AdjustManagementTrust(-2);
                    GetClub(request.ClubId).Dynamics.AdjustTeamMorale(-1);
                    break;
                case PlayerClubRequestResponse.PromiseMoreMinutes:
                case PlayerClubRequestResponse.PromiseHigherRole:
                    Club club = GetClub(request.ClubId);
                    if (!club.Squads.TryGetTeam(player.Id, out ClubTeamType team))
                        throw new InvalidOperationException("The requesting player no longer belongs to this club.");
                    int season = player.CareerHistory.Seasons.Select(item => item.SeasonNumber)
                        .DefaultIfEmpty(1).Max();
                    PlayerSquadExpectationAssessment expectation =
                        PlayerSquadExpectationEngine.Evaluate(club, player, team, season);
                    if (request.Type == PlayerClubRequestType.MorePlayingTime &&
                        response == PlayerClubRequestResponse.PromiseMoreMinutes)
                    {
                        int increment = Math.Max(180, expectation.ExpectedSeasonMinutes / 4);
                        request.Promise(date.Date.AddDays(90), expectation.ActualSeasonMinutes,
                            expectation.ActualSeasonMinutes + increment, season);
                        club.Dynamics.AdjustManagementTrust(2);
                        club.Dynamics.AdjustTeamMorale(1);
                    }
                    else if (request.Type == PlayerClubRequestType.HigherSquadRole &&
                        response == PlayerClubRequestResponse.PromiseHigherRole)
                    {
                        PlayerSquadRole targetRole = (PlayerSquadRole)Math.Max(
                            (int)PlayerSquadRole.KeyPlayer, (int)expectation.Role - 1);
                        request.Promise(date.Date.AddDays(90), expectation.ActualSeasonMinutes,
                            expectation.ActualSeasonMinutes, season, targetRole);
                        club.Dynamics.AdjustManagementTrust(2);
                        club.Dynamics.AdjustTeamMorale(1);
                    }
                    else
                    {
                        throw new InvalidOperationException("The response does not match the player's request type.");
                    }
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(response));
            }
        }

        public int ProcessPlayerRequestPromises(DateTime date)
        {
            int processed = 0;
            foreach (PlayerClubRequest request in _playerRequests.Values
                .Where(item => item.Status == PlayerClubRequestStatus.PromiseActive &&
                    item.PromiseDeadline.HasValue && date.Date >= item.PromiseDeadline.Value)
                .OrderBy(item => item.PromiseDeadline).ThenBy(item => item.Id, StringComparer.Ordinal).ToList())
            {
                Player player = GetPlayer(request.PlayerId);
                Club currentClub = FindOwner(player.Id);
                bool fulfilled = false;
                if (currentClub != null && currentClub.Id == request.ClubId &&
                    currentClub.Squads.TryGetTeam(player.Id, out ClubTeamType team))
                {
                    int season = player.CareerHistory.Seasons.Select(item => item.SeasonNumber)
                        .DefaultIfEmpty(1).Max();
                    if (request.PromisedRole.HasValue)
                    {
                        PlayerSquadExpectationAssessment expectation =
                            PlayerSquadExpectationEngine.Evaluate(currentClub, player, team, season);
                        fulfilled = team == ClubTeamType.FirstTeam &&
                            (int)expectation.Role <= (int)request.PromisedRole.Value;
                    }
                    else
                    {
                        int accumulatedMinutes = player.CareerHistory.Seasons
                            .Where(item => item.SeasonNumber >= request.PromiseSeasonNumber)
                            .Sum(item => item.MinutesPlayed);
                        fulfilled = accumulatedMinutes >= request.TargetMinutes;
                    }
                }
                request.Complete(fulfilled);
                player.Condition.AdjustMorale(fulfilled ? 3 : -6);
                Club promiseClub = GetClub(request.ClubId);
                promiseClub.Dynamics.AdjustManagementTrust(fulfilled ? 4 : -6);
                promiseClub.Dynamics.AdjustTeamMorale(fulfilled ? 2 : -3);
                processed++;
            }
            return processed;
        }

        internal void RestorePlayerRequests(IEnumerable<PlayerClubRequest> requests)
        {
            if (requests == null) throw new ArgumentNullException(nameof(requests));
            var restored = requests.ToList();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (PlayerClubRequest request in restored)
            {
                if (request == null || !ids.Add(request.Id) ||
                    !_world.Players.ContainsKey(request.PlayerId) ||
                    !_world.Clubs.ContainsKey(request.ClubId))
                    throw new FormatException("Restored player requests contain invalid or duplicate references.");
            }
            _playerRequests.Clear();
            foreach (PlayerClubRequest request in restored) _playerRequests.Add(request.Id, request);
        }
    }
}