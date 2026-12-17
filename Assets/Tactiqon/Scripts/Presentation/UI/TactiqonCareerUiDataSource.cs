using System;
using System.Collections.Generic;
using System.Linq;
using Stopwatch = System.Diagnostics.Stopwatch;
using UnityEngine;
using Tactiqon.Application.Career;
using Tactiqon.Application.Transfers;
using Tactiqon.Application.Seasons;
using Tactiqon.Application.Competitions;
using Tactiqon.Domain;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Competitions;
using Tactiqon.Domain.Players;
using Tactiqon.Domain.Transfers;
using Tactiqon.Simulation.Matches;

namespace Tactiqon.Presentation.UI
{
    /// <summary>Connects UI screens to the generated world, club squads and league season.</summary>
    public sealed class TactiqonCareerUiDataSource : ITactiqonUiDataSource
    {
        private readonly GeneratedFootballWorld _world;
        private readonly Club _club;
        private LeagueDefinition _leagueDefinition;
        private LeagueSeason _leagueSeason;
        private readonly CareerState _career;
        private WorldCompetitionManager _competitions;
        private readonly TransferMarket _transferMarket;
        private readonly CareerCalendarProcessor _calendarProcessor = new CareerCalendarProcessor();
        private LiveMatchController _liveMatch;
        private MatchPitchPresentationDriver _pitchPresentation;
        private RenderTexture _pitchTexture;
        private MatchDaySettings _liveMatchSettings;
        private bool _managedIsHome;
        private ClubTeamType _managedTeam = ClubTeamType.FirstTeam;
        private WorldCompetitionReport _lastMatchdayReport;
        private string _matchHomeName;
        private string _matchAwayName;
        private string _selectedPlayerId;
        private ClubSeasonReport _lastClubSeasonReport;
        private MatchLineup _managedLineup;
        private readonly HashSet<string> _queuedSubstitutionOff = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _queuedSubstitutionOn = new HashSet<string>(StringComparer.Ordinal);
        private string _selectedMatchInstructionPlayerId;
        private IReadOnlyList<Player> _scoutingTargetsCache;
        private IReadOnlyList<Player> _transferTargetsCache;
        private IReadOnlyList<Club> _loanDestinationsCache;
        private IReadOnlyList<Player> _freeAgentsCache;
        private Dictionary<string, string> _playerClubNameCache;
        private IReadOnlyList<FinancialTransaction> _recentTransactionsCache;
        private IReadOnlyList<MatchdayFinancialReport> _matchdayReportsCache;
        private IReadOnlyList<PressConferenceRecord> _pressConferenceHistoryCache;
        private ClubFinancialForecast _financialForecastCache;
        private IReadOnlyList<TransferOffer> _transferOffersCache;
        private IReadOnlyList<LoanAgreement> _loanAgreementsCache;
        private IReadOnlyList<Player> _loanCandidatesCache;
        private IReadOnlyList<ClubStaffMember> _scoutsCache;
        private IReadOnlyList<ScoutingReport> _scoutingReportsCache;
        private IReadOnlyList<ClubStaffMember> _staffMembersCache;
        private readonly Dictionary<string, IReadOnlyList<PlayerCareerRankingEntry>> _careerRankingCache =
            new Dictionary<string, IReadOnlyList<PlayerCareerRankingEntry>>(StringComparer.Ordinal);

        public TactiqonCareerUiDataSource(GeneratedFootballWorld world, string activeClubId,
            WorldCompetitionManager competitions, CareerState career,
            ClubSeasonReport restoredLastClubSeasonReport = null)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            if (!_world.TryGetClub(activeClubId, out Club activeClub))
                throw new ArgumentException("The active club does not exist in the generated world.", nameof(activeClubId));
            _club = activeClub;
            _competitions = competitions ?? throw new ArgumentNullException(nameof(competitions));
            _career = career ?? throw new ArgumentNullException(nameof(career));
            _transferMarket = TransferMarket.ForWorld(_world);
            _lastClubSeasonReport = restoredLastClubSeasonReport;

            _leagueDefinition = _world.World.Countries
                .SelectMany(country => country.Leagues)
                .FirstOrDefault(league => league.ClubIds.Contains(activeClubId));
            if (_leagueDefinition == null)
                throw new InvalidOperationException("The active club is not assigned to a league.");
            _leagueSeason = competitions.GetLeague(_leagueDefinition.Id);
            Player firstPlayer = _club.Squad.FirstOrDefault();
            _selectedPlayerId = firstPlayer?.Id;
            if (_club.Dynamics.StartingElevenPlayerIds.Count != 11)
            {
                MatchLineup recommended = BuildLineup(_club, MatchFormation.Create433());
                _club.Dynamics.SetStartingEleven(
                    recommended.StartingEleven.Select(player => player.Id), _club.Squad);
            }

            // Reattach the live match restored by the career save before the UI is opened.
            if (_competitions.DeferredLiveController != null)
            {
                _liveMatch = _competitions.DeferredLiveController;
                _liveMatchSettings = _competitions.GetDeferredManagedMatchSettings();
                _managedIsHome = _liveMatch.HomeClubId == _club.Id;
                if (!_managedIsHome && _liveMatch.AwayClubId != _club.Id)
                    throw new InvalidOperationException("The restored live match does not contain the active career club.");
                _managedLineup = _managedIsHome ? _liveMatch.HomeLineup : _liveMatch.AwayLineup;
                _managedTeam = _managedLineup.Team;
                IReadOnlyList<PlannedSubstitution> pendingSubs = _managedIsHome
                    ? _liveMatch.HomePlannedSubstitutions : _liveMatch.AwayPlannedSubstitutions;
                foreach (PlannedSubstitution pending in pendingSubs.Where(item => item.Minute > _liveMatch.CurrentMinute))
                {
                    _queuedSubstitutionOff.Add(pending.PlayerOffId);
                    _queuedSubstitutionOn.Add(pending.PlayerOnId);
                }
                _matchHomeName = _world.Clubs[_liveMatch.HomeClubId].Name;
                _matchAwayName = _world.Clubs[_liveMatch.AwayClubId].Name;
            }
        }

        public event Action CareerAdvanced;

        private void NotifyCareerAdvanced()
        {
            _club.Dynamics.ReconcileTacticalPlayers(_club.Squad);
            _scoutingTargetsCache = null;
            _transferTargetsCache = null;
            _loanDestinationsCache = null;
            _freeAgentsCache = null;
            _playerClubNameCache = null;
            _recentTransactionsCache = null;
            _matchdayReportsCache = null;
            _pressConferenceHistoryCache = null;
            _financialForecastCache = null;
            _transferOffersCache = null;
            _loanAgreementsCache = null;
            _loanCandidatesCache = null;
            _scoutsCache = null;
            _scoutingReportsCache = null;
            _staffMembersCache = null;
            _careerRankingCache.Clear();
            CareerAdvanced?.Invoke();
        }

        public WorldCompetitionManager Competitions => _competitions;
        public IReadOnlyList<string> RecentLeagueResults
        {
            get
            {
                var results = new List<string>();
                for (int i = 0; i < _leagueSeason.Fixtures.Count; i++)
                {
                    LeagueFixture fixture = _leagueSeason.Fixtures[i];
                    if (fixture.HomeClubId != _club.Id && fixture.AwayClubId != _club.Id)
                        continue;

                    int homeGoals;
                    int awayGoals;
                    if (_leagueSeason.Results.TryGetValue(i, out MatchResult quickResult))
                    {
                        homeGoals = quickResult.HomeGoals;
                        awayGoals = quickResult.AwayGoals;
                    }
                    else if (_leagueSeason.DetailedResults.TryGetValue(i, out MatchDayResult detailedResult))
                    {
                        homeGoals = detailedResult.HomeGoals;
                        awayGoals = detailedResult.AwayGoals;
                    }
                    else
                    {
                        continue;
                    }

                    results.Add(fixture.Round + ". kolo  •  " +
                        GetClub(fixture.HomeClubId).Name + " " + homeGoals + ":" + awayGoals + " " +
                        GetClub(fixture.AwayClubId).Name);
                }

                results.Reverse();
                return results.Take(5).ToList().AsReadOnly();
            }
        }
        public ClubSeasonReport LastClubSeasonReport => _lastClubSeasonReport;

        public string ClubName => _club.Name;
        public string ClubId => _club.Id;
        public int SeasonNumber => _career.SeasonNumber;
        public int TeamMorale => _club.Dynamics.TeamMorale;
        public int TeamChemistry => _club.Dynamics.Chemistry;
        public string ClubCountryId => _club.CountryId;
        public static string FormatSeasonLabel(DateTime date)
        {
            int seasonStartYear = date.Month >= 7 ? date.Year : date.Year - 1;
            return "Sezóna " + seasonStartYear + "/" +
                (seasonStartYear + 1).ToString().Substring(2);
        }

        public string CompetitionName => _leagueDefinition.Name;
        public string SeasonLabel => FormatSeasonLabel(_career.CurrentDate);
        public long ClubBalance => _club.Finances.Balance;
        public long TransferBudget => _club.Finances.TransferBudget;
        public long WeeklyWageBudget => _club.Finances.WeeklyWageBudget;
        public long WeeklyWageTotal => _club.Finances.WeeklyWageTotal;
        public long CommittedIncomingWeeklyWages => _transferMarket.Offers
            .Where(offer => offer.BuyingClubId == _club.Id &&
                (offer.Status == TransferOfferStatus.Pending ||
                 offer.Status == TransferOfferStatus.Accepted) &&
                _career.CurrentDate.Date <= offer.OfferDate.Date.AddDays(7))
            .Sum(offer => _world.Players.TryGetValue(offer.PlayerId, out Player player)
                ? player.Contract.WeeklyWage : 0L);
        public ClubFinancialForecast FinancialForecast =>
            _financialForecastCache ?? (_financialForecastCache =
                ClubFinancialForecast.Calculate(_club, _career.CurrentDate));
        public IReadOnlyList<OutstandingPayrollObligation> OutstandingPayrollObligations =>
            _club.Finances.OutstandingPayrollObligations;
        public IReadOnlyList<FinancialTransaction> RecentTransactions
        {
            get
            {
                if (_recentTransactionsCache == null)
                    _recentTransactionsCache = _club.Finances.Transactions
                        .OrderByDescending(item => item.Date).Take(8).ToList().AsReadOnly();
                return _recentTransactionsCache;
            }
        }
        public string StadiumName => _club.Commercial.Stadium.Name;
        public int StadiumCapacity => _club.Commercial.Stadium.Capacity;
        public int StadiumCondition => _club.Commercial.Stadium.Condition;
        public int StadiumGeneralTicketPrice => _club.Commercial.Stadium.GeneralTicketPrice;
        public int StadiumPremiumTicketPrice => _club.Commercial.Stadium.PremiumTicketPrice;
        public int StadiumFamilyTicketPrice => _club.Commercial.Stadium.FamilyTicketPrice;
        public long StadiumExpansionCost(int additionalSeats) => _club.Commercial.Stadium.EstimateExpansionCost(additionalSeats);
        public long StadiumMaintenanceCost => _club.Commercial.Stadium.MaintenanceCost;
        public IReadOnlyList<SponsorshipAgreement> Sponsorships => _club.Commercial.Sponsors;
        public bool IsSponsorshipActive(string sponsorshipId)
        {
            SponsorshipAgreement agreement = _club.Commercial.Sponsors.FirstOrDefault(item => item.Id == sponsorshipId);
            return agreement != null && agreement.IsActive(_career.CurrentDate);
        }
        public IReadOnlyList<MatchdayFinancialReport> MatchdayReports
        {
            get
            {
                if (_matchdayReportsCache == null)
                    _matchdayReportsCache = _club.Commercial.MatchdayReports
                        .Reverse().Take(8).ToList().AsReadOnly();
                return _matchdayReportsCache;
            }
        }
        public int SupporterBase => _club.Commercial.Supporters.SupporterBase;
        public int SupporterMood => _club.Commercial.Supporters.Mood;
        public int SupporterLoyalty => _club.Commercial.Supporters.Loyalty;
        public int SupporterExpectations => _club.Commercial.Supporters.Expectations;
        public int MediaReputation => _club.Media.Reputation;
        public IReadOnlyList<PressConferenceRecord> PressConferenceHistory
        {
            get
            {
                if (_pressConferenceHistoryCache == null)
                    _pressConferenceHistoryCache = _club.Media.History
                        .Reverse().ToList().AsReadOnly();
                return _pressConferenceHistoryCache;
            }
        }
        public bool CanHoldPressConference => _club.Media.CanHoldConference(_career.CurrentDate);

        public bool HoldPressConference(PressConferenceApproach approach)
        {
            if (!CanHoldPressConference) return false;
            _club.Media.HoldConference(_career.CurrentDate, approach, _club.Dynamics,
                _club.Commercial.Supporters);
            NotifyCareerAdvanced();
            return true;
        }

        public bool SetTicketPrices(int general, int premium, int family)
        {
            if (general < 1 || general > 500 || premium < general || premium > 1000 || family < 1 || family > 500)
                return false;
            _club.Commercial.Stadium.SetTicketPrices(general, premium, family);
            NotifyCareerAdvanced();
            return true;
        }

        public bool ExpandStadium(int additionalSeats)
        {
            if (additionalSeats < 100 || additionalSeats > 50000 ||
                _club.Commercial.Stadium.Capacity + additionalSeats > 150000)
                return false;
            long cost = _club.Commercial.Stadium.EstimateExpansionCost(additionalSeats);
            string transactionId = "stadium_expansion_" + _club.Commercial.Stadium.Name + "_" +
                _club.Commercial.Stadium.Capacity;
            var transaction = new FinancialTransaction(transactionId, _career.CurrentDate,
                FinancialTransactionType.OtherExpense, cost, "Stadium expansion");
            if (!_club.Finances.CanRecord(transaction)) return false;
            _club.Commercial.Stadium.Expand(additionalSeats, _club.Finances, _career.CurrentDate);
            NotifyCareerAdvanced();
            return true;
        }

        public bool MaintainStadium()
        {
            if (_club.Commercial.Stadium.Condition >= 100) return false;
            string maintenanceId = "manual_" + _career.CurrentDate.ToString("yyyyMMdd");
            var transaction = new FinancialTransaction("stadium_maintenance_" + maintenanceId,
                _career.CurrentDate, FinancialTransactionType.OtherExpense,
                _club.Commercial.Stadium.MaintenanceCost, "Stadium maintenance");
            if (!_club.Finances.CanRecord(transaction)) return false;
            _club.Commercial.Stadium.ApplyMaintenance(_club.Finances, _career.CurrentDate, maintenanceId);
            NotifyCareerAdvanced();
            return true;
        }
        public int ClubReputation => _club.Commercial.Reputation.Value;
        public int LeaguePosition
        {
            get
            {
                IReadOnlyList<LeagueTableEntry> standings = _leagueSeason.Table.Standings;
                bool hasPlayedMatches = false;
                for (int i = 0; i < standings.Count; i++)
                {
                    if (standings[i].Played > 0)
                    {
                        hasPlayedMatches = true;
                        break;
                    }
                }
                if (!hasPlayedMatches) return 0;

                for (int i = 0; i < standings.Count; i++)
                    if (standings[i].ClubId == _club.Id)
                        return i + 1;
                return 0;
            }
        }
        public int LeaguePoints => _leagueSeason.Table.Standings.FirstOrDefault(entry => entry.ClubId == _club.Id)?.Points ?? 0;
        public IReadOnlyList<Player> FirstTeamPlayers => _club.Squad;
        public string TacticalFormationName => _club.Dynamics.TacticalFormationName;
        public int TacticalPressing => _club.Dynamics.TacticalPressing;
        public int TacticalTempo => _club.Dynamics.TacticalTempo;
        public int TacticalWidth => _club.Dynamics.TacticalWidth;
        public int TacticalDefensiveLine => _club.Dynamics.TacticalDefensiveLine;
        public int TacticalMentality => _club.Dynamics.TacticalMentality;
        public IReadOnlyList<string> StartingElevenPlayerIds => _club.Dynamics.StartingElevenPlayerIds;
        public ClubPlayerTacticalInstruction GetPlayerTacticalInstruction(string playerId) =>
            _club.Dynamics.GetPlayerTacticalInstruction(playerId);

        public bool SetTacticalFormation(string formationName)
        {
            _club.Dynamics.SetTacticalFormation(formationName);
            NotifyCareerAdvanced();
            return true;
        }

        public bool SetTeamTactics(MatchTactics tactics)
        {
            if (tactics == null) return false;
            _club.Dynamics.SetTeamTactics(tactics.Pressing, tactics.Tempo, tactics.Width,
                tactics.DefensiveLine, tactics.Mentality);
            if (_liveMatch != null && !_liveMatch.IsComplete)
                _liveMatch.ChangeTactics(_managedIsHome, tactics);
            RefreshMatchPitchPresentation();
            NotifyCareerAdvanced();
            return true;
        }

        public bool SetStartingEleven(IReadOnlyList<string> playerIds)
        {
            if (playerIds == null) return false;
            _club.Dynamics.SetStartingEleven(playerIds, _club.Squad);
            NotifyCareerAdvanced();
            return true;
        }

        public bool SetPlayerTacticalInstruction(string playerId, MatchPlayerRole role,
            MatchPlayerFocus focus)
        {
            _club.Dynamics.SetPlayerTacticalInstruction(playerId, role.ToString(),
                focus.ToString(), _club.Squad);
            if (_liveMatch != null && !_liveMatch.IsComplete &&
                MatchInstructionPlayers.Any(player => player.Id == playerId))
                _liveMatch.ChangePlayerInstruction(_managedIsHome,
                    new MatchPlayerInstruction(playerId, role, focus));
            RefreshMatchPitchPresentation();
            NotifyCareerAdvanced();
            return true;
        }
        public IReadOnlyList<PlayerCareerRankingEntry> CareerTopScorers =>
            GetCachedCareerRanking("scorers", () => PlayerCareerLeaderboard.GetTopScorers(_world, 10));
        public IReadOnlyList<PlayerCareerRankingEntry> CareerTopAssists =>
            GetCachedCareerRanking("assists", () => PlayerCareerLeaderboard.GetTopAssists(_world, 10));
        public IReadOnlyList<PlayerCareerRankingEntry> CareerTopAppearances =>
            GetCachedCareerRanking("appearances", () => PlayerCareerLeaderboard.GetTopAppearances(_world, 10));
        public IReadOnlyList<PlayerCareerRankingEntry> CareerTopGoalkeeperSaves =>
            GetCachedCareerRanking("saves", () => PlayerCareerLeaderboard.GetTopGoalkeepersBySaves(_world, 10));
        public IReadOnlyList<PlayerCareerRankingEntry> CareerTopCleanSheets =>
            GetCachedCareerRanking("clean-sheets", () => PlayerCareerLeaderboard.GetTopGoalkeepersByCleanSheets(_world, 10));
        public IReadOnlyList<PlayerCareerRankingEntry> CareerTopShots =>
            GetCachedCareerRanking("shots", () => PlayerCareerLeaderboard.GetTopShots(_world, 10));
        public IReadOnlyList<PlayerCareerRankingEntry> CareerTopKeyPasses =>
            GetCachedCareerRanking("key-passes", () => PlayerCareerLeaderboard.GetTopKeyPasses(_world, 10));
        public IReadOnlyList<PlayerCareerRankingEntry> CareerTopTackles =>
            GetCachedCareerRanking("tackles", () => PlayerCareerLeaderboard.GetTopTackles(_world, 10));
        public IReadOnlyList<PlayerCareerRankingEntry> CareerTopRatedPlayers =>
            GetCachedCareerRanking("ratings", () => PlayerCareerLeaderboard.GetTopRatedPlayers(_world, 10, 10));

        private IReadOnlyList<PlayerCareerRankingEntry> GetCachedCareerRanking(
            string key, Func<IReadOnlyList<PlayerCareerRankingEntry>> create)
        {
            if (_careerRankingCache.TryGetValue(key, out IReadOnlyList<PlayerCareerRankingEntry> cached))
                return cached;
            cached = create();
            _careerRankingCache.Add(key, cached);
            return cached;
        }
        public IReadOnlyList<Player> TransferTargets
        {
            get
            {
                if (_transferTargetsCache != null) return _transferTargetsCache;
                var ownedIds = new HashSet<string>(_club.Squads.GetAllPlayers()
                    .Select(player => player.Id), StringComparer.Ordinal);
                _transferTargetsCache = _transferMarket.GetContractedPlayersAvailable(_career.CurrentDate)
                    .Where(player => !ownedIds.Contains(player.Id)).ToList().AsReadOnly();
                return _transferTargetsCache;
            }
        }
        public IReadOnlyList<Player> FreeAgents
        {
            get
            {
                if (_freeAgentsCache == null) _freeAgentsCache = _transferMarket.FreeAgents;
                return _freeAgentsCache;
            }
        }
        public IReadOnlyList<TransferOffer> TransferOffers
        {
            get
            {
                if (_transferOffersCache == null)
                    _transferOffersCache = _transferMarket.Offers
                        .Where(offer => offer.BuyingClubId == _club.Id || offer.SellingClubId == _club.Id)
                        .OrderByDescending(offer => offer.OfferDate).ToList().AsReadOnly();
                return _transferOffersCache;
            }
        }
        public IReadOnlyList<LoanAgreement> LoanAgreements
        {
            get
            {
                if (_loanAgreementsCache == null)
                    _loanAgreementsCache = _transferMarket.Loans
                        .Where(loan => loan.ParentClubId == _club.Id || loan.BorrowingClubId == _club.Id)
                        .OrderByDescending(loan => loan.Status).ThenBy(loan => loan.EndDate)
                        .ToList().AsReadOnly();
                return _loanAgreementsCache;
            }
        }
        public IReadOnlyList<Player> LoanCandidates
        {
            get
            {
                if (_loanCandidatesCache == null)
                    _loanCandidatesCache = _club.Squads.GetAllPlayers()
                        .Where(player => _club.Squads.TryGetTeam(player.Id, out ClubTeamType team) &&
                            (team == ClubTeamType.FirstTeam || team == ClubTeamType.BTeam))
                        .OrderBy(player => player.FullName).ToList().AsReadOnly();
                return _loanCandidatesCache;
            }
        }
        public IReadOnlyList<Club> LoanDestinations
        {
            get
            {
                if (_loanDestinationsCache == null)
                    _loanDestinationsCache = _world.Clubs.Values
                        .Where(club => club.Id != _club.Id).OrderBy(club => club.Name).ToList().AsReadOnly();
                return _loanDestinationsCache;
            }
        }
        public string GetPlayerName(string playerId) =>
            _world.Players.TryGetValue(playerId, out Player player) ? player.FullName : playerId;
        public bool IsTransferWindowOpen => TransferWindow.Summer(_career.CurrentDate.Year).IsOpen(_career.CurrentDate) ||
            TransferWindow.Winter(_career.CurrentDate.Year).IsOpen(_career.CurrentDate);
        public string TransferWindowStatus => IsTransferWindowOpen
            ? "Přestupové okno je otevřené"
            : "Přestupové okno je zavřené • další okno " +
                (_career.CurrentDate.Month < 7 ? "1. července – 31. srpna " + _career.CurrentDate.Year :
                    "1.–31. ledna " + (_career.CurrentDate.Year + 1));
        public IReadOnlyList<Player> U19Players => _club.Squads.GetPlayers(ClubTeamType.U19);
        public IReadOnlyList<Player> U15Players => _club.Squads.GetPlayers(ClubTeamType.U15);
        public IReadOnlyList<Player> BTeamPlayers => _club.Squads.GetPlayers(ClubTeamType.BTeam);
        public bool HasBTeam => _club.Squads.IsBTeamUnlocked;
        public bool HasNextBTeamMatch => FindNextOptionalFixture(ClubTeamType.BTeam, out _, out _) != null;
        public bool HasNextU19Match => FindNextOptionalFixture(ClubTeamType.U19, out _, out _) != null;
        public bool HasNextU15Match => FindNextOptionalFixture(ClubTeamType.U15, out _, out _) != null;
        public string NextBTeamOpponent => GetOptionalOpponent(ClubTeamType.BTeam);
        public string NextU19Opponent => GetOptionalOpponent(ClubTeamType.U19);
        public string NextU15Opponent => GetOptionalOpponent(ClubTeamType.U15);
        public string NextBTeamMatchLabel => GetOptionalMatchLabel(ClubTeamType.BTeam);
        public string NextU19MatchLabel => GetOptionalMatchLabel(ClubTeamType.U19);
        public string NextU15MatchLabel => GetOptionalMatchLabel(ClubTeamType.U15);
        public int GetYouthCoachBonus(string playerId)
        {
            Player player = _club.Squads.GetAllPlayers().FirstOrDefault(item => item.Id == playerId);
            return player == null ? 0 : ClubSeasonProcessor.CalculateYouthCoachBonus(_club, player);
        }
        public bool CanManagePlayerDevelopment(string playerId)
        {
            return !string.IsNullOrWhiteSpace(playerId) &&
                _club.Squads.GetAllPlayers().Any(player => player.Id == playerId && player.IsActive);
        }
        public bool SetPlayerTrainingFocus(string playerId, PlayerTrainingFocus focus)
        {
            if (!CanManagePlayerDevelopment(playerId) ||
                !Enum.IsDefined(typeof(PlayerTrainingFocus), focus)) return false;
            Player player = _club.Squads.GetAllPlayers().First(item => item.Id == playerId);
            if (player.DevelopmentProfile.TrainingFocus == focus) return true;
            player.DevelopmentProfile.SetTrainingFocus(focus);
            NotifyCareerAdvanced();
            return true;
        }
        public IReadOnlyList<Player> ScoutingTargets
        {
            get
            {
                if (_scoutingTargetsCache != null) return _scoutingTargetsCache;
                var ownedIds = new HashSet<string>(_club.Squads.GetAllPlayers()
                    .Select(player => player.Id), StringComparer.Ordinal);
                _scoutingTargetsCache = _world.Players.Values
                    .Where(player => !ownedIds.Contains(player.Id))
                    .OrderBy(player => player.FullName, StringComparer.OrdinalIgnoreCase)
                    .ToList().AsReadOnly();
                return _scoutingTargetsCache;
            }
        }
        public IReadOnlyList<ClubStaffMember> Scouts
        {
            get
            {
                if (_scoutsCache == null)
                    _scoutsCache = _club.Staff.Members
                        .Where(member => member.Role == StaffRole.Scout).ToList().AsReadOnly();
                return _scoutsCache;
            }
        }
        public IReadOnlyList<ScoutingReport> ScoutingReports
        {
            get
            {
                if (_scoutingReportsCache == null)
                    _scoutingReportsCache = _club.Scouting.Reports
                        .OrderByDescending(report => report.ReportDate).ToList().AsReadOnly();
                return _scoutingReportsCache;
            }
        }

        public IReadOnlyList<ClubStaffMember> StaffMembers
        {
            get
            {
                if (_staffMembersCache == null)
                    _staffMembersCache = _club.Staff.Members
                        .OrderBy(member => member.Role).ThenByDescending(member => member.Quality)
                        .ToList().AsReadOnly();
                return _staffMembersCache;
            }
        }

        public bool HireStaff(StaffRole role)
        {
            if (role == StaffRole.Scout) return HireScout();
            int capacity = StaffCapacity(role);
            if (capacity <= 0 || _club.Staff.Count(role) >= capacity) return false;

            int currentCount = _club.Staff.Count(role);
            int quality = Math.Min(92, 55 + (currentCount * 7));
            long wage = StaffBaseWage(role) + (quality * 100L);
            string id = "staff_" + _club.Id + "_" + Guid.NewGuid().ToString("N");
            var member = new ClubStaffMember(id, StaffRoleName(role) + " " + (currentCount + 1),
                role, quality, 2 + currentCount, wage);
            _club.Staff.Hire(member, _club.Finances);
            NotifyCareerAdvanced();
            return true;
        }

        public bool FireStaff(string staffId)
        {
            ClubStaffMember member = _club.Staff.Members.FirstOrDefault(item => item.Id == staffId);
            if (member == null) return false;
            _club.Staff.Fire(staffId, _club.Finances);
            NotifyCareerAdvanced();
            return true;
        }

        private static int StaffCapacity(StaffRole role)
        {
            switch (role)
            {
                case StaffRole.HeadCoach: return 1;
                case StaffRole.AssistantCoach: return 2;
                case StaffRole.GoalkeepingCoach: return 1;
                case StaffRole.FitnessCoach: return 1;
                case StaffRole.Physio: return 2;
                case StaffRole.Scout: return 3;
                case StaffRole.DirectorOfFootball: return 1;
                case StaffRole.Analyst: return 2;
                case StaffRole.YouthCoach: return 2;
                default: return 0;
            }
        }

        private static long StaffBaseWage(StaffRole role)
        {
            switch (role)
            {
                case StaffRole.HeadCoach: return 10000;
                case StaffRole.AssistantCoach: return 6000;
                case StaffRole.GoalkeepingCoach: return 5500;
                case StaffRole.FitnessCoach: return 6000;
                case StaffRole.Physio: return 5000;
                case StaffRole.DirectorOfFootball: return 9000;
                case StaffRole.Analyst: return 5000;
                case StaffRole.YouthCoach: return 6500;
                default: return 3500;
            }
        }

        private static string StaffRoleName(StaffRole role)
        {
            switch (role)
            {
                case StaffRole.HeadCoach: return "Hlavní trenér";
                case StaffRole.AssistantCoach: return "Asistent trenéra";
                case StaffRole.GoalkeepingCoach: return "Trenér brankářů";
                case StaffRole.FitnessCoach: return "Kondiční trenér";
                case StaffRole.Physio: return "Fyzioterapeut";
                case StaffRole.Scout: return "Skaut";
                case StaffRole.DirectorOfFootball: return "Sportovní ředitel";
                case StaffRole.Analyst: return "Analytik";
                case StaffRole.YouthCoach: return "Trenér mládeže";
                default: return role.ToString();
            }
        }

        public bool HireScout()
        {
            if (_club.Staff.Count(StaffRole.Scout) >= 3) return false;
            string id = "scout_" + _club.Id + "_" + Guid.NewGuid().ToString("N");
            int quality = Math.Min(90, 50 + (_club.Staff.Count(StaffRole.Scout) * 8));
            var scout = new ClubStaffMember(id, "Nový skaut " + (_club.Staff.Count(StaffRole.Scout) + 1),
                StaffRole.Scout, quality, 2, 3500 + ((quality - 50) * 100));
            _club.Staff.Hire(scout, _club.Finances);
            NotifyCareerAdvanced();
            return true;
        }

        public bool FireScout(string scoutId)
        {
            ClubStaffMember scout = _club.Staff.Members.FirstOrDefault(member =>
                member.Id == scoutId && member.Role == StaffRole.Scout);
            return scout != null && FireStaff(scoutId);
        }

        public bool ScoutPlayer(string playerId)
        {
            if (_club.Staff.Best(StaffRole.Scout) == null) return false;
            if (!_world.Players.TryGetValue(playerId, out Player player) ||
                _club.Squads.GetAllPlayers().Any(owned => owned.Id == playerId)) return false;
            _club.Scouting.Scout(player, _club.Staff.Best(StaffRole.Scout), _career.CurrentDate);
            NotifyCareerAdvanced();
            return true;
        }

        public Player SelectedPlayer
        {
            get
            {
                if (string.IsNullOrEmpty(_selectedPlayerId)) return null;
                if (_world.Players.TryGetValue(_selectedPlayerId, out Player active)) return active;
                return _world.RetiredPlayers.TryGetValue(_selectedPlayerId, out Player retired)
                    ? retired : null;
            }
        }
        public IReadOnlyList<LeagueTableEntry> LeagueStandings => _leagueSeason.Table.Standings;
        public bool HasNextMatchday =>
            _competitions.HasScheduledRound(_competitions.GetNextWorldRound()) ||
            (_competitions.GetNextWorldRound() > 35 && _competitions.IsReadyToFinalize);
        public string NextMatchdayLabel
        {
            get
            {
                LeagueFixture fixture = FindNextFixture();
                if (fixture != null)
                    return fixture.Round + ". kolo • " +
                        (fixture.HomeClubId == _club.Id ? "DOMA" : "VENKU");
                int round = _competitions.GetNextWorldRound();
                if (round > 35)
                    return _competitions.IsReadyToFinalize
                        ? "Uzavřít sezonu • zahájit další"
                        : "Sezona čeká na dokončení soutěží";
                if (round % 4 == 0 && round / 4 <= 7)
                    return "Domácí pohár • " + (round / 4) + ". kolo";
                if (round >= 2 && round <= 30 && (round - 2) % 4 == 0)
                    return "Liga mistrů • " + ((round - 2) / 4 + 1) + ". kolo";
                if (round == 31) return "Liga mistrů • play-off";
                if (round == 32) return "Liga mistrů • osmifinále";
                if (round == 33) return "Liga mistrů • čtvrtfinále";
                if (round == 34) return "Liga mistrů • semifinále";
                if (round == 35) return "Liga mistrů • finále";
                return "Volný týden • " + round + ". týden sezóny";
            }
        }
        public bool HasMatchPlayback => _liveMatch != null;
        public bool MatchPlaybackIsComplete => _liveMatch != null && _liveMatch.IsComplete;
        public bool MatchPlaybackIsHalfTime => _liveMatch != null &&
            _liveMatch.State == MatchPlaybackState.HalfTime;
        public int MatchPlaybackMinute => _liveMatch == null ? 0 : _liveMatch.CurrentMinute;
        public int MatchPlaybackSpeed => _liveMatch == null ? 1 : _liveMatch.SpeedMultiplier;
        public int MatchHomeGoals => _liveMatch == null ? 0 : _liveMatch.HomeGoals;
        public int MatchAwayGoals => _liveMatch == null ? 0 : _liveMatch.AwayGoals;
        public MatchTeamStatistics MatchHomeStatistics => _liveMatch?.LiveHomeStatistics;
        public MatchTeamStatistics MatchAwayStatistics => _liveMatch?.LiveAwayStatistics;
        public MatchMomentumReport MatchMomentum => _liveMatch == null ? null : _liveMatch.GetMomentum();
        public string MatchHomeName => _matchHomeName ?? string.Empty;
        public string MatchAwayName => _matchAwayName ?? string.Empty;
        public int LastMatchdayMatchCount => _lastMatchdayReport == null ? 0 : _lastMatchdayReport.MatchesPlayed;
        public bool HasLiveMatch => _liveMatch != null && !_liveMatch.IsComplete;
        public bool IsAutomatedCompetitionMatchday => _liveMatch == null && _lastMatchdayReport != null;
        public IReadOnlyList<MatchEvent> MatchPlaybackEvents => _liveMatch == null
            ? Array.Empty<MatchEvent>() : _liveMatch.LiveEvents;
        public MatchPitchFrame LivePitchFrame => _liveMatch == null ? null : _liveMatch.CreatePitchFrame();
        public Texture MatchPitchTexture => _pitchTexture;

        public void AttachMatchPitchPresentation(MatchPitchPresentationDriver driver, RenderTexture target)
        {
            _pitchPresentation = driver;
            _pitchTexture = target;
            if (_liveMatch != null && _pitchPresentation != null)
                _pitchPresentation.Bind(_liveMatch);
        }

        public void SetMatchPitchCameraMode(MatchPitchCameraMode mode)
        {
            _pitchPresentation?.SetCameraMode(mode);
        }

        public void SetMatchPitchPresentationVisible(bool visible)
        {
            _pitchPresentation?.SetPresentationVisible(visible);
        }

        private void RefreshMatchPitchPresentation()
        {
            _pitchPresentation?.RefreshFromController();
        }
        public MatchDebrief MatchDebrief => _liveMatch == null || !_liveMatch.IsComplete
            ? null : MatchDebriefBuilder.Build(_liveMatch.Result);
        public bool ManagedMatchTeamIsHome => _managedIsHome;
        public IReadOnlyList<MatchPlayerPerformance> MatchPlayerPerformances =>
            _liveMatch == null || _liveMatch.IsComplete
                ? Array.Empty<MatchPlayerPerformance>()
                : _liveMatch.GetLivePerformances(_managedIsHome);

        public IReadOnlyList<Player> MatchSubstitutionOutOptions
        {
            get
            {
                if (_liveMatch == null || _managedLineup == null) return Array.Empty<Player>();
                HashSet<string> activeIds = new HashSet<string>(LivePitchFrame.Players
                    .Where(player => player.IsHome == _managedIsHome && player.IsOnPitch)
                    .Select(player => player.PlayerId), StringComparer.Ordinal);
                return _managedLineup.StartingEleven.Concat(_managedLineup.Bench)
                    .Where(player => activeIds.Contains(player.Id) && !_queuedSubstitutionOff.Contains(player.Id))
                    .ToList().AsReadOnly();
            }
        }
        public IReadOnlyList<Player> MatchSubstitutionInOptions
        {
            get
            {
                if (_liveMatch == null || _managedLineup == null) return Array.Empty<Player>();
                HashSet<string> activeIds = new HashSet<string>(LivePitchFrame.Players
                    .Where(player => player.IsHome == _managedIsHome && player.IsOnPitch)
                    .Select(player => player.PlayerId), StringComparer.Ordinal);
                return _managedLineup.Bench
                    .Where(player => !activeIds.Contains(player.Id) && !_queuedSubstitutionOn.Contains(player.Id))
                    .ToList().AsReadOnly();
            }
        }
        public IReadOnlyList<PlannedSubstitution> MatchPlannedSubstitutions =>
            _liveMatch == null ? Array.Empty<PlannedSubstitution>() :
                (_managedIsHome ? _liveMatch.HomePlannedSubstitutions : _liveMatch.AwayPlannedSubstitutions);
        public int MatchSubstitutionWindowsUsed => _liveMatch == null ? 0 :
            _liveMatch.GetPlannedSubstitutionWindowCount(_managedIsHome);
        public int MatchNextSubstitutionMinute => _liveMatch == null || _liveMatch.IsComplete
            ? 0 : _liveMatch.GetNextSubstitutionMinute();
        public bool MatchCanScheduleSubstitution => _liveMatch != null &&
            _liveMatch.CanQueueSubstitution(_managedIsHome);
        public IReadOnlyList<Player> MatchInstructionPlayers
        {
            get
            {
                if (_liveMatch == null || _liveMatch.IsComplete)
                    return Array.Empty<Player>();
                HashSet<string> activeIds = new HashSet<string>(LivePitchFrame.Players
                    .Where(player => player.IsHome == _managedIsHome && player.IsOnPitch)
                    .Select(player => player.PlayerId), StringComparer.Ordinal);
                return MatchPlayerPerformances
                    .Where(performance => activeIds.Contains(performance.Player.Id))
                    .Select(performance => performance.Player)
                    .ToList().AsReadOnly();
            }
        }
        public string SelectedMatchInstructionPlayerId => _selectedMatchInstructionPlayerId;
        public MatchPlayerInstruction GetMatchPlayerInstruction(string playerId) =>
            _liveMatch == null ? null : _liveMatch.GetPlayerInstruction(_managedIsHome, playerId);

        public string NextOpponent
        {
            get
            {
                LeagueFixture fixture = FindNextFixture();
                if (fixture != null)
                {
                    string opponentId = fixture.HomeClubId == _club.Id ? fixture.AwayClubId : fixture.HomeClubId;
                    return _world.TryGetClub(opponentId, out Club opponent) ? opponent.Name : "Neznámý soupeř";
                }
                int round = _competitions.GetNextWorldRound();
                if (round > 35) return "Sezóna dokončena";
                if (round % 4 == 0 && round / 4 <= 7)
                {
                    KnockoutFixture cupFixture = _competitions.DomesticCups.GetCup(_club.CountryId)
                        .CurrentFixtures.FirstOrDefault(item =>
                            item.HomeClubId == _club.Id || item.AwayClubId == _club.Id);
                    if (cupFixture != null)
                    {
                        string opponentId = cupFixture.HomeClubId == _club.Id
                            ? cupFixture.AwayClubId : cupFixture.HomeClubId;
                        return _world.Clubs[opponentId].Name;
                    }
                    return "Domácí pohár • bez zápasu klubu";
                }
                LeagueFixture continentalFixture = null;
                if (round >= 2 && round <= 30 && (round - 2) % 4 == 0)
                {
                    int continentalRound = (round - 2) / 4 + 1;
                    continentalFixture = _competitions.ChampionsLeague.LeagueFixtures
                        .FirstOrDefault(item => item.Round == continentalRound &&
                            (item.HomeClubId == _club.Id || item.AwayClubId == _club.Id));
                }
                else if (round == 31)
                {
                    KnockoutFixture playoffFixture = _competitions.ChampionsLeague.Playoff?.CurrentFixtures
                        .FirstOrDefault(item => item.HomeClubId == _club.Id || item.AwayClubId == _club.Id);
                    if (playoffFixture != null)
                        return _world.Clubs[playoffFixture.HomeClubId == _club.Id
                            ? playoffFixture.AwayClubId : playoffFixture.HomeClubId].Name;
                }
                else if (round >= 32 && round <= 35)
                {
                    KnockoutFixture knockoutFixture = _competitions.ChampionsLeague.Knockout?.CurrentFixtures
                        .FirstOrDefault(item => item.HomeClubId == _club.Id || item.AwayClubId == _club.Id);
                    if (knockoutFixture != null)
                        return _world.Clubs[knockoutFixture.HomeClubId == _club.Id
                            ? knockoutFixture.AwayClubId : knockoutFixture.HomeClubId].Name;
                }
                if (continentalFixture != null)
                    return _world.Clubs[continentalFixture.HomeClubId == _club.Id
                        ? continentalFixture.AwayClubId : continentalFixture.HomeClubId].Name;
                return round >= 2 && round <= 35 &&
                    ((round <= 30 && (round - 2) % 4 == 0) || round >= 31)
                    ? "Liga mistrů • bez zápasu klubu" : "Volný týden";
            }
        }

        public string NextMatchLabel => NextMatchdayLabel;

        private LeagueFixture FindNextFixture()
        {
            int index = FindNextFixtureIndex();
            return index < 0 ? null : _leagueSeason.Fixtures[index];
        }

        public string GetPlayerClubName(string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId)) return string.Empty;
            if (_playerClubNameCache == null)
            {
                _playerClubNameCache = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (Club club in _world.Clubs.Values)
                {
                    foreach (Player player in club.Squads.GetAllPlayers())
                    {
                        if (player != null && !string.IsNullOrWhiteSpace(player.Id) &&
                            !_playerClubNameCache.ContainsKey(player.Id))
                            _playerClubNameCache.Add(player.Id, club.Name);
                    }
                }
            }

            return _playerClubNameCache.TryGetValue(playerId, out string clubName)
                ? clubName : string.Empty;
        }

        public bool MakeTransferOffer(string playerId, long addOnBonus = 0, int sellOnPercentage = 0, long offerFee = 0)
        {
            if (addOnBonus < 0) throw new ArgumentOutOfRangeException(nameof(addOnBonus));
            if (sellOnPercentage < 0 || sellOnPercentage > 100)
                throw new ArgumentOutOfRangeException(nameof(sellOnPercentage));
            if (offerFee < 0) throw new ArgumentOutOfRangeException(nameof(offerFee));
            Player player = _world.Players.TryGetValue(playerId, out Player found) ? found : null;
            if (player == null || string.IsNullOrEmpty(GetPlayerClubName(playerId))) return false;
            long fee = offerFee > 0
                ? offerFee
                : TransferMarket.EstimateMarketValue(player, _career.CurrentDate);
            long committedTransferFees = _transferMarket.Offers
                .Where(offer => offer.BuyingClubId == _club.Id &&
                    (offer.Status == TransferOfferStatus.Pending ||
                     offer.Status == TransferOfferStatus.Accepted))
                .Sum(offer => offer.Fee);
            long availableTransferBudget = Math.Max(0, _club.Finances.TransferBudget -
                committedTransferFees);
            if (fee > availableTransferBudget || fee > _club.Finances.Balance)
                throw new InvalidOperationException("Nabízená částka překračuje dostupný volný přestupový rozpočet nebo zůstatek klubu.");
            string offerId = "offer_" + _club.Id + "_" + Guid.NewGuid().ToString("N");
            _transferMarket.MakeOffer(offerId, playerId, _club.Id, fee, _career.CurrentDate, sellOnPercentage, addOnBonus);
            NotifyCareerAdvanced();
            return true;
        }

        public bool CompleteAcceptedTransfer(string offerId)
        {
            TransferOffer offer = _transferMarket.Offers.FirstOrDefault(item => item.Id == offerId);
            if (offer == null || offer.Status != TransferOfferStatus.Accepted || offer.BuyingClubId != _club.Id)
                return false;
            if (!_world.Players.TryGetValue(offer.PlayerId, out Player player))
                throw new InvalidOperationException("The player from the accepted offer could not be found.");

            ClubTeamType destination = player.Age <= 15 ? ClubTeamType.U15 :
                player.Age < 20 ? ClubTeamType.U19 : ClubTeamType.FirstTeam;
            _transferMarket.CompleteTransfer(offerId, destination, _career.CurrentDate);
            NotifyCareerAdvanced();
            return true;
        }

        public bool ArrangePlayerLoan(string playerId, string borrowingClubId, int durationDays, long loanFee)
        {
            if (durationDays < 1 || durationDays > 365)
                throw new ArgumentOutOfRangeException(nameof(durationDays));
            if (loanFee < 0)
                throw new ArgumentOutOfRangeException(nameof(loanFee));
            if (!LoanCandidates.Any(player => player.Id == playerId))
                return false;
            Club borrower = GetClub(borrowingClubId);
            if (borrower.Id == _club.Id) return false;
            Player player = _world.Players[playerId];
            ClubTeamType destinationTeam = player.Age >= 20
                ? ClubTeamType.FirstTeam : ClubTeamType.U19;
            string loanId = "loan_" + _club.Id + "_" + Guid.NewGuid().ToString("N");
            _transferMarket.ArrangeLoan(loanId, playerId, borrower.Id, _career.CurrentDate,
                _career.CurrentDate.AddDays(durationDays), loanFee, destinationTeam);
            NotifyCareerAdvanced();
            return true;
        }

        public bool CanRecallPlayerLoan(string loanId)
        {
            LoanAgreement loan = _transferMarket.Loans.FirstOrDefault(item =>
                item.Id == loanId && item.ParentClubId == _club.Id &&
                item.Status == LoanAgreementStatus.Active);
            return loan != null && _career.CurrentDate.Date > loan.StartDate.Date &&
                _career.CurrentDate.Date < loan.EndDate.Date;
        }

        public bool RecallPlayerLoan(string loanId)
        {
            LoanAgreement loan = _transferMarket.Loans.FirstOrDefault(item =>
                item.Id == loanId && item.ParentClubId == _club.Id &&
                item.Status == LoanAgreementStatus.Active);
            if (loan == null) return false;
            _transferMarket.RecallLoan(loanId, _career.CurrentDate);
            NotifyCareerAdvanced();
            return true;
        }

        public bool CanExtendPlayerLoan(string loanId, int additionalDays)
        {
            if (additionalDays < 1 || additionalDays > 180) return false;
            LoanAgreement loan = _transferMarket.Loans.FirstOrDefault(item =>
                item.Id == loanId && item.ParentClubId == _club.Id &&
                item.Status == LoanAgreementStatus.Active);
            if (loan == null || _career.CurrentDate.Date >= loan.EndDate.Date ||
                !_world.Players.TryGetValue(loan.PlayerId, out Player player))
                return false;
            DateTime proposedEnd = loan.EndDate.AddDays(additionalDays);
            return proposedEnd.Date <= loan.StartDate.AddDays(365).Date &&
                proposedEnd.Date <= player.Contract.EndDate.Date;
        }

        public bool ExtendPlayerLoan(string loanId, int additionalDays)
        {
            if (!CanExtendPlayerLoan(loanId, additionalDays)) return false;
            LoanAgreement loan = _transferMarket.Loans.First(item => item.Id == loanId);
            _transferMarket.ExtendLoan(loanId, _career.CurrentDate,
                loan.EndDate.AddDays(additionalDays));
            NotifyCareerAdvanced();
            return true;
        }

        public bool RespondToTransferOffer(string offerId, bool accept)
        {
            TransferOffer offer = _transferMarket.Offers.FirstOrDefault(item =>
                item.Id == offerId && item.SellingClubId == _club.Id &&
                item.Status == TransferOfferStatus.Pending);
            if (offer == null) return false;
            if (accept) _transferMarket.AcceptOffer(offerId);
            else _transferMarket.RejectOffer(offerId);
            NotifyCareerAdvanced();
            return true;
        }

        public bool SignFreeAgent(string playerId)
        {
            Player player = _transferMarket.FreeAgents.FirstOrDefault(item => item.Id == playerId);
            if (player == null) return false;
            ClubTeamType team = player.Age <= 15 ? ClubTeamType.U15 :
                player.Age < 20 ? ClubTeamType.U19 : ClubTeamType.FirstTeam;
            long wage = Math.Max(1, player.Contract.WeeklyWage);
            _transferMarket.SignFreeAgent(playerId, _club.Id, team, _career.CurrentDate, wage);
            NotifyCareerAdvanced();
            return true;
        }

        public string GetClubName(string clubId)
        {
            return _world.TryGetClub(clubId, out Club club) ? club.Name : clubId;
        }

        /// <summary>Simulates the rest of the world round, then starts the managed fixture as a live match.</summary>
        private LeagueFixture FindNextOptionalFixture(ClubTeamType team,
            out LeagueSeason selectedLeague, out int selectedIndex)
        {
            selectedLeague = null;
            selectedIndex = -1;
            int nextRound = _competitions.GetNextWorldRound();
            if (nextRound < 1 || nextRound > 35 ||
                _club.Squads.GetPlayers(team).Count(player =>
                    player.IsActive && player.Condition.IsMatchFit) < 11)
                return null;
            IEnumerable<LeagueSeason> candidates;
            if (team == ClubTeamType.BTeam)
            {
                if (!_club.Squads.IsBTeamUnlocked ||
                    string.IsNullOrWhiteSpace(_club.BTeamLeagueId))
                    return null;
                _competitions.BTeamCompetitions.PrepareForMatchDate(
                    GetNextWorldMatchDate().AddDays(2));
                if (!_competitions.BTeamCompetitions.Leagues.TryGetValue(
                    _club.BTeamLeagueId, out LeagueSeason bTeamLeague))
                    return null;
                candidates = new[] { bTeamLeague };
            }
            else
            {
                string ageToken = team == ClubTeamType.U19 ? "u19" : "u15";
                candidates = _competitions.AcademyCompetitions.Leagues.Values
                    .Where(league => league.LeagueId.IndexOf(ageToken,
                        StringComparison.OrdinalIgnoreCase) >= 0);
            }

            foreach (LeagueSeason league in candidates.OrderBy(item => item.LeagueId, StringComparer.Ordinal))
            {
                for (int index = 0; index < league.Fixtures.Count; index++)
                {
                    LeagueFixture fixture = league.Fixtures[index];
                    if (fixture.Round != nextRound || league.IsFixturePlayed(index) ||
                        (fixture.HomeClubId != _club.Id && fixture.AwayClubId != _club.Id))
                        continue;
                    if (selectedLeague == null ||
                        fixture.Round < selectedLeague.Fixtures[selectedIndex].Round)
                    {
                        selectedLeague = league;
                        selectedIndex = index;
                    }
                }
            }
            return selectedLeague == null ? null : selectedLeague.Fixtures[selectedIndex];
        }

        private string GetOptionalOpponent(ClubTeamType team)
        {
            LeagueFixture fixture = FindNextOptionalFixture(team, out _, out _);
            if (fixture == null) return "Žádné naplánované utkání";
            string opponentId = fixture.HomeClubId == _club.Id
                ? fixture.AwayClubId : fixture.HomeClubId;
            return GetClub(opponentId).Name;
        }

        private string GetOptionalMatchLabel(ClubTeamType team)
        {
            LeagueFixture fixture = FindNextOptionalFixture(team, out _, out _);
            return fixture == null ? "Žádný další zápas" :
                fixture.Round + ". kolo • " + GetOptionalOpponent(team);
        }

        public void PlayNextBTeamMatch() => StartOptionalManagedMatch(ClubTeamType.BTeam);
        public void PlayNextU19Match() => StartOptionalManagedMatch(ClubTeamType.U19);
        public void PlayNextU15Match() => StartOptionalManagedMatch(ClubTeamType.U15);

        private void StartOptionalManagedMatch(ClubTeamType team)
        {
            if (_liveMatch != null && !_liveMatch.IsComplete)
                throw new InvalidOperationException("Nejprve dokonči právě rozehraný zápas.");
            if (_liveMatch != null)
            {
                _liveMatch = null;
                _liveMatchSettings = null;
            }
            if (_competitions.HasDeferredManagedMatch)
                throw new InvalidOperationException("Nejprve dokonči právě rozehraný zápas.");
            DateTime matchDate = GetNextWorldMatchDate().AddDays(
                team == ClubTeamType.BTeam ? 2 : 0);
            if (team == ClubTeamType.BTeam)
                _competitions.BTeamCompetitions.PrepareForMatchDate(matchDate);
            LeagueFixture fixture = FindNextOptionalFixture(team,
                out LeagueSeason league, out int fixtureIndex);
            if (fixture == null)
                throw new InvalidOperationException("Pro vybraný tým není v aktuálním kalendářním týdnu dostupný další zápas.");
            int seed = unchecked(20261212 + fixture.Round * 7919 +
                _career.SeasonNumber * 104729 + StableHash(league.LeagueId));
            _competitions.PrepareOptionalManagedMatch(league.LeagueId,
                fixtureIndex, team, matchDate, seed, _club.Id);
            StartDeferredLiveMatch();
        }

        private void StartDeferredLiveMatch()
        {
            if (!_competitions.HasDeferredManagedMatch)
                throw new InvalidOperationException("There is no deferred managed fixture to start.");
            Club home = _competitions.DeferredHomeClub;
            Club away = _competitions.DeferredAwayClub;
            MatchLineup homeLineup = _competitions.DeferredHomeLineup;
            MatchLineup awayLineup = _competitions.DeferredAwayLineup;
            MatchTactics homeTactics = _competitions.DeferredHomeTactics;
            MatchTactics awayTactics = _competitions.DeferredAwayTactics;
            if (home == null || away == null || homeLineup == null || awayLineup == null ||
                homeTactics == null || awayTactics == null ||
                (home.Id != _club.Id && away.Id != _club.Id))
                throw new InvalidOperationException("The deferred match is missing the managed club's lineup or tactics.");

            _liveMatchSettings = _competitions.GetDeferredManagedMatchSettings();
            _managedIsHome = home.Id == _club.Id;
            int matchKind = _competitions.DeferredMatchKind;
            if (matchKind == 0 || matchKind >= 3)
                _calendarProcessor.ProcessInterveningDays(_world, _career,
                    _liveMatchSettings.MatchDate, 55, 80);
            _managedTeam = matchKind == 1 || matchKind == 2
                ? (ClubTeamType)_competitions.DeferredTeamType
                : ClubTeamType.FirstTeam;
            if (_managedTeam == ClubTeamType.FirstTeam)
            {
                MatchFormation formation = CreateMatchFormation(_club.Dynamics.TacticalFormationName);
                MatchLineup freshManagedLineup = BuildManagedLineup(_club, formation, 65);
                var freshManagedTactics = new MatchTactics(
                    _club.Dynamics.TacticalPressing, _club.Dynamics.TacticalTempo,
                    _club.Dynamics.TacticalWidth, _club.Dynamics.TacticalDefensiveLine,
                    _club.Dynamics.TacticalMentality);
                _competitions.UpdateDeferredManagedLineup(_club.Id,
                    freshManagedLineup, freshManagedTactics);
                homeLineup = _competitions.DeferredHomeLineup;
                awayLineup = _competitions.DeferredAwayLineup;
                homeTactics = _competitions.DeferredHomeTactics;
                awayTactics = _competitions.DeferredAwayTactics;
            }
            _managedLineup = _managedIsHome ? homeLineup : awayLineup;
            _selectedMatchInstructionPlayerId = null;
            _queuedSubstitutionOff.Clear();
            _queuedSubstitutionOn.Clear();
            _matchHomeName = home.Name;
            _matchAwayName = away.Name;
            _liveMatch = new LiveMatchController(home, away, homeLineup, awayLineup,
                homeTactics, awayTactics, _liveMatchSettings);
            _liveMatch.Start();
            _competitions.RegisterDeferredLiveController(_liveMatch);
            if (_pitchPresentation != null) _pitchPresentation.Bind(_liveMatch);
            RefreshMatchPitchPresentation();
            NotifyCareerAdvanced();
        }

        private DateTime GetNextWorldMatchDate()
        {
            return _world.IsDayProcessed(_career.CurrentDate)
                ? _career.CurrentDate.Date.AddDays(7)
                : _career.CurrentDate.Date;
        }

        private static int StableHash(string value)
        {
            unchecked
            {
                int hash = 17;
                foreach (char character in value) hash = hash * 31 + character;
                return hash;
            }
        }

        public void PlayNextMatchday()
        {
            var timer = Stopwatch.StartNew();
            try
            {
                PlayNextMatchdayCore();
            }
            finally
            {
                timer.Stop();
                if (timer.ElapsedMilliseconds >= 50)
                    UnityEngine.Debug.LogWarning("[Tactiqon][Performance] World matchday processing: " +
                        timer.ElapsedMilliseconds + " ms.");
            }
        }

        private void PrepareNextMatchdayWithTiming()
        {
            var timer = Stopwatch.StartNew();
            _calendarProcessor.PrepareNextMatchday(_world, _career, 55, 80);
            timer.Stop();
            if (timer.ElapsedMilliseconds >= 50)
                UnityEngine.Debug.LogWarning("[Tactiqon][Performance] Calendar recovery, payroll and AI market: " +
                    timer.ElapsedMilliseconds + " ms.");
        }

        private WorldCompetitionReport PlayWorldRoundWithTiming(int round, DateTime matchDate,
            int seed, string managedClubId = null, MatchLineup managedLineup = null,
            MatchTactics managedTactics = null, bool deferManagedMatch = false)
        {
            var timer = Stopwatch.StartNew();
            WorldCompetitionReport report = _competitions.PlayRound(round, matchDate, seed,
                managedClubId, managedLineup, managedTactics, deferManagedMatch);
            timer.Stop();
            if (timer.ElapsedMilliseconds >= 50)
                UnityEngine.Debug.LogWarning("[Tactiqon][Performance] Competition round simulation: " +
                    timer.ElapsedMilliseconds + " ms.");
            return report;
        }

        private void PlayNextMatchdayCore()
        {
            if (_liveMatch != null && !_liveMatch.IsComplete)
                throw new InvalidOperationException("Finish the current live match before starting another matchday.");
            if (_liveMatch != null)
            {
                _liveMatch = null;
                _liveMatchSettings = null;
            }

            int nextWorldRound = _competitions.GetNextWorldRound();
            if (nextWorldRound > 35)
            {
                CompleteCareerSeason();
                NotifyCareerAdvanced();
                return;
            }

            int fixtureIndex = FindNextFixtureIndex();
            if (fixtureIndex < 0 && !_competitions.HasScheduledRound(nextWorldRound))
                throw new InvalidOperationException("There are no remaining scheduled world competition fixtures.");

            // Advance the complete world calendar once. Only build a managed lineup
            // when the club actually has a first-team fixture in this world week.
            PrepareNextMatchdayWithTiming();
            int seed = unchecked(20261212 + nextWorldRound * 7919 +
                _career.SeasonNumber * 104729);
            if (fixtureIndex < 0)
                _calendarProcessor.ProcessInterveningDays(_world, _career,
                    _career.CurrentDate.AddDays(2), 55, 80);
            if (!_competitions.HasManagedFirstTeamFixture(nextWorldRound, _club.Id))
            {
                _lastMatchdayReport = PlayWorldRoundWithTiming(nextWorldRound,
                    _career.CurrentDate, seed);
                _liveMatch = null;
                _liveMatchSettings = null;
                NotifyCareerAdvanced();
                return;
            }

            MatchFormation formation = CreateMatchFormation(_club.Dynamics.TacticalFormationName);
            int matchImportance = fixtureIndex >= 0
                ? MatchImportanceCalculator.CalculateLeagueFixtureImportance(
                    _leagueSeason, _leagueSeason.Fixtures[fixtureIndex], _club.Id)
                : 50;
            MatchLineup managedLineup = BuildManagedLineup(_club, formation, matchImportance);
            var managedTactics = new MatchTactics(
                _club.Dynamics.TacticalPressing, _club.Dynamics.TacticalTempo,
                _club.Dynamics.TacticalWidth, _club.Dynamics.TacticalDefensiveLine,
                _club.Dynamics.TacticalMentality);
            _lastMatchdayReport = PlayWorldRoundWithTiming(nextWorldRound,
                _career.CurrentDate, seed, _club.Id, managedLineup,
                managedTactics, deferManagedMatch: true);

            if (_competitions.HasDeferredManagedMatch)
                StartDeferredLiveMatch();
            else
            {
                _liveMatch = null;
                _liveMatchSettings = null;
                NotifyCareerAdvanced();
            }
        }

        private void CompleteCareerSeason()
        {
            if (!_competitions.IsReadyToFinalize)
                throw new InvalidOperationException("The season cannot close until every competition has completed.");

            int completedSeason = _career.SeasonNumber;
            int seasonSeed = unchecked(_world.Seed ^ (completedSeason * 104729) ^ 0x5A17);
            CareerSeasonTransitionResult transition =
                new CareerSeasonTransitionProcessor().CompleteSeason(
                    _career, _world, _competitions, seasonSeed);
            _lastClubSeasonReport = transition.PlayerProgression.ClubReports
                .FirstOrDefault(report => report.ClubId == _club.Id);
            _competitions = transition.NextCompetitions;

            _leagueDefinition = _world.World.Countries
                .SelectMany(country => country.Leagues)
                .FirstOrDefault(league => league.ClubIds.Contains(_club.Id));
            if (_leagueDefinition == null)
                throw new InvalidOperationException("The managed club was not assigned to a league after season promotion and relegation.");
            _leagueSeason = _competitions.GetLeague(_leagueDefinition.Id);

            _liveMatch = null;
            _liveMatchSettings = null;
            _managedLineup = null;
            _managedTeam = ClubTeamType.FirstTeam;
            _lastMatchdayReport = null;
            _matchHomeName = null;
            _matchAwayName = null;
            _queuedSubstitutionOff.Clear();
            _queuedSubstitutionOn.Clear();
        }

        private static MatchLineup BuildLineup(Club club, MatchFormation formation,
            int matchImportance = 50)
        {
            MatchSquadRecommendation recommendation =
                MatchSquadAnalyzer.RecommendFirstTeam(club, formation, 9, matchImportance);
            return MatchSquadAnalyzer.CreateLineup(club, recommendation);
        }

        private static MatchLineup BuildManagedLineup(Club club, MatchFormation formation,
            int matchImportance)
        {
            List<Player> eligible = club.Squad.Where(player => player != null &&
                player.IsActive && player.Condition.IsMatchFit).ToList();
            List<string> savedIds = club.Dynamics.StartingElevenPlayerIds.ToList();
            bool savedLineupValid = savedIds.Count == 11 &&
                savedIds.Distinct(StringComparer.Ordinal).Count() == 11 &&
                savedIds.All(id => club.Squad.Any(player => player.Id == id && player.IsActive));
            List<string> selectedIds = savedLineupValid
                ? savedIds.Where(id => eligible.Any(player => player.Id == id)).ToList()
                : new List<string>();
            if (selectedIds.Count < 11)
            {
                MatchSquadRecommendation recommendation =
                    MatchSquadAnalyzer.RecommendFirstTeam(club, formation, 9, matchImportance);
                foreach (Player recommended in recommendation.StartingEleven)
                {
                    if (selectedIds.Count >= 11) break;
                    if (!selectedIds.Contains(recommended.Id, StringComparer.Ordinal))
                        selectedIds.Add(recommended.Id);
                }
                foreach (Player candidate in eligible.OrderByDescending(player => player.OverallRating))
                {
                    if (selectedIds.Count >= 11) break;
                    if (!selectedIds.Contains(candidate.Id, StringComparer.Ordinal))
                        selectedIds.Add(candidate.Id);
                }
            }

            var selectedSet = new HashSet<string>(selectedIds, StringComparer.Ordinal);
            List<string> benchIds = eligible.Where(player => !selectedSet.Contains(player.Id))
                .OrderByDescending(player => player.OverallRating)
                .ThenBy(player => player.Id, StringComparer.Ordinal)
                .Take(9).Select(player => player.Id).ToList();
            var instructions = new List<MatchPlayerInstruction>();
            foreach (ClubPlayerTacticalInstruction saved in club.Dynamics.PlayerTacticalInstructions)
            {
                if (!selectedSet.Contains(saved.PlayerId) &&
                    !benchIds.Contains(saved.PlayerId, StringComparer.Ordinal)) continue;
                if (!Enum.TryParse(saved.Role, out MatchPlayerRole role) ||
                    !Enum.TryParse(saved.Focus, out MatchPlayerFocus focus)) continue;
                instructions.Add(new MatchPlayerInstruction(saved.PlayerId, role, focus));
            }
            return new MatchLineup(club, ClubTeamType.FirstTeam, selectedIds,
                benchIds, formation: formation, instructions: instructions);
        }

        private static MatchFormation CreateMatchFormation(string name)
        {
            switch (name)
            {
                case "4-2-3-1": return MatchFormation.Create4231();
                case "4-4-2": return MatchFormation.Create442();
                case "3-5-2": return MatchFormation.Create352();
                case "3-4-3": return MatchFormation.Create343();
                case "5-4-1": return MatchFormation.Create541();
                default: return MatchFormation.Create433();
            }
        }

        public void AdvanceMatchPlayback(double realSeconds)
        {
            var timer = Stopwatch.StartNew();
            try
            {
                AdvanceMatchPlaybackCore(realSeconds);
            }
            finally
            {
                timer.Stop();
                if (timer.ElapsedMilliseconds >= 25)
                    UnityEngine.Debug.LogWarning("[Tactiqon][Performance] Live match update: " +
                        timer.ElapsedMilliseconds + " ms.");
            }
        }

        private void AdvanceMatchPlaybackCore(double realSeconds)
        {
            if (_liveMatch == null)
                throw new InvalidOperationException("There is no live match to advance.");
            _liveMatch.AdvanceFrame(realSeconds);
            RefreshMatchPitchPresentation();
            if (_liveMatch.IsComplete && _competitions.HasDeferredManagedMatch)
            {
                MatchDayResult completedResult = _liveMatch.Result;
                if (_competitions.DeferredMatchKind == 0)
                    _calendarProcessor.ProcessInterveningDays(_world, _career,
                        _liveMatchSettings.MatchDate.AddDays(2), 55, 80);
                _lastMatchdayReport = _competitions.CompleteDeferredManagedMatch(completedResult);
                if (_competitions.HasDeferredManagedMatch)
                    StartDeferredLiveMatch();
                else
                    NotifyCareerAdvanced();
            }
        }

        public void ContinueAfterHalfTime()
        {
            if (_liveMatch == null)
                throw new InvalidOperationException("There is no live match to continue.");
            _liveMatch.ContinueAfterHalfTime();
            RefreshMatchPitchPresentation();
            NotifyCareerAdvanced();
        }

        public void SetMatchPlaybackSpeed(int multiplier)
        {
            if (_liveMatch == null)
                throw new InvalidOperationException("There is no live match to adjust.");
            _liveMatch.SetSpeed(multiplier);
        }

        public void ApplyMatchTactics(MatchTactics tactics)
        {
            if (_liveMatch == null)
                throw new InvalidOperationException("There is no live match to manage.");
            if (_managedTeam == ClubTeamType.FirstTeam)
                _club.Dynamics.SetTeamTactics(tactics.Pressing, tactics.Tempo, tactics.Width,
                    tactics.DefensiveLine, tactics.Mentality);
            _liveMatch.ChangeTactics(_managedIsHome, tactics);
            RefreshMatchPitchPresentation();
            NotifyCareerAdvanced();
        }

        public void QueueMatchSubstitution(string playerOffId, string playerOnId)
        {
            if (_liveMatch == null)
                throw new InvalidOperationException("There is no live match to manage.");
            _liveMatch.QueueSubstitution(_managedIsHome, playerOffId, playerOnId);
            RefreshMatchPitchPresentation();
            _queuedSubstitutionOff.Add(playerOffId);
            _queuedSubstitutionOn.Add(playerOnId);
            NotifyCareerAdvanced();
        }

        public void SelectMatchInstructionPlayer(string playerId)
        {
            if (_liveMatch == null)
                throw new InvalidOperationException("There is no live match to manage.");
            if (!MatchInstructionPlayers.Any(player => player.Id == playerId))
                throw new InvalidOperationException("Choose a player who is currently on the pitch.");
            _selectedMatchInstructionPlayerId = playerId;
        }

        public void ApplyMatchPlayerInstruction(string playerId, MatchPlayerRole role, MatchPlayerFocus focus)
        {
            if (_liveMatch == null)
                throw new InvalidOperationException("There is no live match to manage.");
            if (!MatchInstructionPlayers.Any(player => player.Id == playerId))
                throw new InvalidOperationException("Choose a player who is currently on the pitch.");
            _selectedMatchInstructionPlayerId = playerId;
            if (_managedTeam == ClubTeamType.FirstTeam)
                _club.Dynamics.SetPlayerTacticalInstruction(playerId, role.ToString(),
                    focus.ToString(), _club.Squad);
            _liveMatch.ChangePlayerInstruction(_managedIsHome,
                new MatchPlayerInstruction(playerId, role, focus));
            RefreshMatchPitchPresentation();
            NotifyCareerAdvanced();
        }

        private int FindNextFixtureIndex()
        {
            // The managed club may have a scheduled rest week while the next
            // league fixture is in a later world-calendar round. Never jump ahead
            // to that future fixture: the current round must be advanced first.
            int nextWorldRound = _competitions.GetNextWorldRound();
            if (nextWorldRound < 1 || nextWorldRound > 35) return -1;

            for (int i = 0; i < _leagueSeason.Fixtures.Count; i++)
            {
                LeagueFixture fixture = _leagueSeason.Fixtures[i];
                if (fixture.Round == nextWorldRound &&
                    !_leagueSeason.IsFixturePlayed(i) &&
                    (fixture.HomeClubId == _club.Id || fixture.AwayClubId == _club.Id))
                    return i;
            }
            return -1;
        }

        private Club GetClub(string clubId)
        {
            if (!_world.TryGetClub(clubId, out Club club))
                throw new InvalidOperationException("A scheduled club is missing from the generated world: " + clubId);
            return club;
        }

        public void SelectPlayer(string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId) ||
                (!_world.Players.ContainsKey(playerId) && !_world.RetiredPlayers.ContainsKey(playerId)))
                throw new ArgumentException("The selected player does not exist in the career world.", nameof(playerId));
            _selectedPlayerId = playerId;
        }

        private ClubTeamType? GetAcademyPromotionDestination(Player player, ClubTeamType currentTeam)
        {
            if (player == null) return null;
            if (currentTeam == ClubTeamType.U15)
            {
                return player.Age >= 14 &&
                    _club.Squads.GetPlayers(ClubTeamType.U19).Count < 25
                    ? ClubTeamType.U19 : (ClubTeamType?)null;
            }

            if (currentTeam == ClubTeamType.U19 && player.Age >= 15)
            {
                // A managed or AI B-team is the preferred bridge into senior football.
                // If it is unavailable/full, allow a direct first-team promotion instead.
                if (_club.Squads.IsBTeamUnlocked &&
                    _club.Squads.GetPlayers(ClubTeamType.BTeam).Count < 25)
                    return ClubTeamType.BTeam;
                if (_club.Squads.GetPlayers(ClubTeamType.FirstTeam).Count < 28)
                    return ClubTeamType.FirstTeam;
            }

            return null;
        }

        public bool CanPromoteAcademyPlayer(string playerId)
        {
            Player player = _club.Squads.GetAllPlayers().FirstOrDefault(item => item.Id == playerId);
            if (player == null || !_club.Squads.TryGetTeam(playerId, out ClubTeamType currentTeam))
                return false;
            return GetAcademyPromotionDestination(player, currentTeam).HasValue;
        }

        public string GetAcademyPromotionLabel(string playerId)
        {
            Player player = _club.Squads.GetAllPlayers().FirstOrDefault(item => item.Id == playerId);
            if (player == null || !_club.Squads.TryGetTeam(playerId, out ClubTeamType currentTeam))
                return "Povýšení nedostupné";

            ClubTeamType? destination = GetAcademyPromotionDestination(player, currentTeam);
            if (!destination.HasValue) return "Nelze povýšit";
            switch (destination.Value)
            {
                case ClubTeamType.U19: return "Povýšit do U19";
                case ClubTeamType.BTeam: return "Povýšit do B-týmu";
                case ClubTeamType.FirstTeam: return "Povýšit do A-týmu";
                default: return "Povýšit";
            }
        }

        public bool PromoteAcademyPlayer(string playerId)
        {
            Player player = _club.Squads.GetAllPlayers().FirstOrDefault(item => item.Id == playerId);
            if (player == null || !_club.Squads.TryGetTeam(playerId, out ClubTeamType currentTeam))
                return false;

            ClubTeamType? destination = GetAcademyPromotionDestination(player, currentTeam);
            if (!destination.HasValue) return false;

            _club.Squads.MovePlayer(playerId, destination.Value);
            if (destination.Value == ClubTeamType.FirstTeam)
                _club.Finances.SetPlayerWages(_club.Squads.GetAllPlayers()
                    .Sum(item => item.Contract.WeeklyWage));
            NotifyCareerAdvanced();
            return true;
        }
    }
}