using System;
using System.Collections.Generic;
using UnityEngine;
using Tactiqon.Application.Seasons;
using Tactiqon.Domain.Competitions;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;
using Tactiqon.Domain.Transfers;
using Tactiqon.Simulation.Matches;

namespace Tactiqon.Presentation.UI
{
    /// <summary>Presentation and career-action contract backed by the active generated career.</summary>
    public interface ITactiqonUiDataSource
    {
        string ClubName { get; }
        string ClubId { get; }
        string CompetitionName { get; }
        string SeasonLabel { get; }
        string NextOpponent { get; }
        string NextMatchLabel { get; }
        long ClubBalance { get; }
        long TransferBudget { get; }
        long WeeklyWageBudget { get; }
        long WeeklyWageTotal { get; }
        long CommittedIncomingWeeklyWages { get; }
        ClubFinancialForecast FinancialForecast { get; }
        IReadOnlyList<OutstandingPayrollObligation> OutstandingPayrollObligations { get; }
        IReadOnlyList<Tactiqon.Domain.Clubs.FinancialTransaction> RecentTransactions { get; }
        string StadiumName { get; }
        int StadiumCapacity { get; }
        int StadiumCondition { get; }
        int StadiumGeneralTicketPrice { get; }
        int StadiumPremiumTicketPrice { get; }
        int StadiumFamilyTicketPrice { get; }
        long StadiumExpansionCost(int additionalSeats);
        long StadiumMaintenanceCost { get; }
        IReadOnlyList<Tactiqon.Domain.Clubs.SponsorshipAgreement> Sponsorships { get; }
        bool IsSponsorshipActive(string sponsorshipId);
        IReadOnlyList<Tactiqon.Domain.Clubs.MatchdayFinancialReport> MatchdayReports { get; }
        int SupporterBase { get; }
        int SupporterMood { get; }
        int SupporterLoyalty { get; }
        int SupporterExpectations { get; }
        int MediaReputation { get; }
        IReadOnlyList<Tactiqon.Domain.Clubs.PressConferenceRecord> PressConferenceHistory { get; }
        bool CanHoldPressConference { get; }
        bool HoldPressConference(Tactiqon.Domain.Clubs.PressConferenceApproach approach);
        bool SetTicketPrices(int general, int premium, int family);
        bool ExpandStadium(int additionalSeats);
        bool MaintainStadium();
        int ClubReputation { get; }
        int TeamMorale { get; }
        int TeamChemistry { get; }
        int LeaguePosition { get; }
        int LeaguePoints { get; }
        IReadOnlyList<Player> FirstTeamPlayers { get; }
        string TacticalFormationName { get; }
        int TacticalPressing { get; }
        int TacticalTempo { get; }
        int TacticalWidth { get; }
        int TacticalDefensiveLine { get; }
        int TacticalMentality { get; }
        IReadOnlyList<string> StartingElevenPlayerIds { get; }
        ClubPlayerTacticalInstruction GetPlayerTacticalInstruction(string playerId);
        bool SetTacticalFormation(string formationName);
        bool SetTeamTactics(MatchTactics tactics);
        bool SetStartingEleven(IReadOnlyList<string> playerIds);
        bool SetPlayerTacticalInstruction(string playerId, MatchPlayerRole role, MatchPlayerFocus focus);
        ClubSeasonReport LastClubSeasonReport { get; }
        IReadOnlyList<PlayerCareerRankingEntry> CareerTopScorers { get; }
        IReadOnlyList<PlayerCareerRankingEntry> CareerTopAssists { get; }
        IReadOnlyList<PlayerCareerRankingEntry> CareerTopAppearances { get; }
        IReadOnlyList<PlayerCareerRankingEntry> CareerTopGoalkeeperSaves { get; }
        IReadOnlyList<PlayerCareerRankingEntry> CareerTopCleanSheets { get; }
        IReadOnlyList<PlayerCareerRankingEntry> CareerTopShots { get; }
        IReadOnlyList<PlayerCareerRankingEntry> CareerTopKeyPasses { get; }
        IReadOnlyList<PlayerCareerRankingEntry> CareerTopTackles { get; }
        IReadOnlyList<PlayerCareerRankingEntry> CareerTopRatedPlayers { get; }
        IReadOnlyList<Player> TransferTargets { get; }
        IReadOnlyList<Player> FreeAgents { get; }
        IReadOnlyList<TransferOffer> TransferOffers { get; }
        IReadOnlyList<LoanAgreement> LoanAgreements { get; }
        IReadOnlyList<Player> LoanCandidates { get; }
        IReadOnlyList<Tactiqon.Domain.Clubs.Club> LoanDestinations { get; }
        string GetPlayerName(string playerId);
        bool ArrangePlayerLoan(string playerId, string borrowingClubId, int durationDays, long loanFee);
        bool RecallPlayerLoan(string loanId);
        bool CanRecallPlayerLoan(string loanId);
        bool ExtendPlayerLoan(string loanId, int additionalDays);
        bool CanExtendPlayerLoan(string loanId, int additionalDays);
        bool IsTransferWindowOpen { get; }
        string TransferWindowStatus { get; }
        string GetPlayerClubName(string playerId);
        bool MakeTransferOffer(string playerId, long addOnBonus = 0, int sellOnPercentage = 0, long offerFee = 0);
        bool SignFreeAgent(string playerId);
        bool CompleteAcceptedTransfer(string offerId);
        bool RespondToTransferOffer(string offerId, bool accept);
        IReadOnlyList<Player> U19Players { get; }
        IReadOnlyList<Player> U15Players { get; }
        IReadOnlyList<Player> BTeamPlayers { get; }
        bool HasBTeam { get; }
        bool HasNextBTeamMatch { get; }
        bool HasNextU19Match { get; }
        bool HasNextU15Match { get; }
        string NextBTeamOpponent { get; }
        string NextU19Opponent { get; }
        string NextU15Opponent { get; }
        string NextBTeamMatchLabel { get; }
        string NextU19MatchLabel { get; }
        string NextU15MatchLabel { get; }
        void PlayNextBTeamMatch();
        void PlayNextU19Match();
        void PlayNextU15Match();
        bool CanPromoteAcademyPlayer(string playerId);
        string GetAcademyPromotionLabel(string playerId);
        int GetYouthCoachBonus(string playerId);
        bool CanManagePlayerDevelopment(string playerId);
        bool SetPlayerTrainingFocus(string playerId, PlayerTrainingFocus focus);
        IReadOnlyList<Player> ScoutingTargets { get; }
        IReadOnlyList<Tactiqon.Domain.Clubs.ClubStaffMember> Scouts { get; }
        IReadOnlyList<Tactiqon.Domain.Clubs.ClubStaffMember> StaffMembers { get; }
        bool HireStaff(Tactiqon.Domain.Clubs.StaffRole role);
        bool FireStaff(string staffId);
        IReadOnlyList<Tactiqon.Domain.Clubs.ScoutingReport> ScoutingReports { get; }
        bool HireScout();
        bool FireScout(string scoutId);
        bool ScoutPlayer(string playerId);
        Player SelectedPlayer { get; }
        IReadOnlyList<LeagueTableEntry> LeagueStandings { get; }
        bool HasNextMatchday { get; }
        string NextMatchdayLabel { get; }
        bool HasMatchPlayback { get; }
        bool MatchPlaybackIsComplete { get; }
        bool MatchPlaybackIsHalfTime { get; }
        int MatchPlaybackMinute { get; }
        int MatchPlaybackSpeed { get; }
        int MatchHomeGoals { get; }
        int MatchAwayGoals { get; }
        MatchTeamStatistics MatchHomeStatistics { get; }
        MatchTeamStatistics MatchAwayStatistics { get; }
        MatchMomentumReport MatchMomentum { get; }
        string MatchHomeName { get; }
        string MatchAwayName { get; }
        int LastMatchdayMatchCount { get; }
        IReadOnlyList<MatchEvent> MatchPlaybackEvents { get; }
        MatchPitchFrame LivePitchFrame { get; }
        Texture MatchPitchTexture { get; }
        void AttachMatchPitchPresentation(MatchPitchPresentationDriver driver, RenderTexture target);
        void SetMatchPitchCameraMode(MatchPitchCameraMode mode);
        void SetMatchPitchPresentationVisible(bool visible);
        MatchDebrief MatchDebrief { get; }
        bool ManagedMatchTeamIsHome { get; }
        IReadOnlyList<MatchPlayerPerformance> MatchPlayerPerformances { get; }
        IReadOnlyList<Player> MatchSubstitutionOutOptions { get; }
        IReadOnlyList<Player> MatchSubstitutionInOptions { get; }
        IReadOnlyList<PlannedSubstitution> MatchPlannedSubstitutions { get; }
        int MatchSubstitutionWindowsUsed { get; }
        int MatchNextSubstitutionMinute { get; }
        bool MatchCanScheduleSubstitution { get; }
        IReadOnlyList<Player> MatchInstructionPlayers { get; }
        string SelectedMatchInstructionPlayerId { get; }
        MatchPlayerInstruction GetMatchPlayerInstruction(string playerId);
        void SelectMatchInstructionPlayer(string playerId);
        void QueueMatchSubstitution(string playerOffId, string playerOnId);
        void ApplyMatchPlayerInstruction(string playerId, MatchPlayerRole role, MatchPlayerFocus focus);
        void PlayNextMatchday();
        void AdvanceMatchPlayback(double realSeconds);
        void ContinueAfterHalfTime();
        void SetMatchPlaybackSpeed(int multiplier);
        void ApplyMatchTactics(MatchTactics tactics);
        string GetClubName(string clubId);
        void SelectPlayer(string playerId);
        bool PromoteAcademyPlayer(string playerId);
    }

    /// <summary>Clearly-labelled fallback data used only when no career has been created.</summary>
    public sealed class TactiqonPreviewDataSource : ITactiqonUiDataSource
    {
        public string ClubName => "Tactiqon FC";
        public string ClubId => string.Empty;
        public string CompetitionName => "Alsvik Liga";
        public string SeasonLabel => "Náhledová sezóna";
        public string NextOpponent => "Soupeř bude doplněn";
        public string NextMatchLabel => "Kariéra zatím není načtena";
        public long ClubBalance => 0;
        public long TransferBudget => 0;
        public long WeeklyWageBudget => 0;
        public long WeeklyWageTotal => 0;
        public long CommittedIncomingWeeklyWages => 0;
        public ClubFinancialForecast FinancialForecast => null;
        public IReadOnlyList<OutstandingPayrollObligation> OutstandingPayrollObligations =>
            Array.Empty<OutstandingPayrollObligation>();
        public IReadOnlyList<Tactiqon.Domain.Clubs.FinancialTransaction> RecentTransactions => new List<Tactiqon.Domain.Clubs.FinancialTransaction>();
        public string StadiumName => "Stadion není načten";
        public int StadiumCapacity => 0;
        public int StadiumCondition => 0;
        public int StadiumGeneralTicketPrice => 0;
        public int StadiumPremiumTicketPrice => 0;
        public int StadiumFamilyTicketPrice => 0;
        public long StadiumExpansionCost(int additionalSeats) => 0;
        public long StadiumMaintenanceCost => 0;
        public IReadOnlyList<Tactiqon.Domain.Clubs.SponsorshipAgreement> Sponsorships => new List<Tactiqon.Domain.Clubs.SponsorshipAgreement>();
        public bool IsSponsorshipActive(string sponsorshipId) => false;
        public IReadOnlyList<Tactiqon.Domain.Clubs.MatchdayFinancialReport> MatchdayReports => new List<Tactiqon.Domain.Clubs.MatchdayFinancialReport>();
        public int SupporterBase => 0;
        public int SupporterMood => 0;
        public int SupporterLoyalty => 0;
        public int SupporterExpectations => 0;
        public int MediaReputation => 0;
        public IReadOnlyList<Tactiqon.Domain.Clubs.PressConferenceRecord> PressConferenceHistory => new List<Tactiqon.Domain.Clubs.PressConferenceRecord>();
        public bool CanHoldPressConference => false;
        public bool HoldPressConference(Tactiqon.Domain.Clubs.PressConferenceApproach approach) => false;
        public bool SetTicketPrices(int general, int premium, int family) => false;
        public bool ExpandStadium(int additionalSeats) => false;
        public bool MaintainStadium() => false;
        public int ClubReputation => 0;
        public int TeamMorale => 0;
        public int TeamChemistry => 0;
        public int LeaguePosition => 0;
        public int LeaguePoints => 0;
        public IReadOnlyList<Player> FirstTeamPlayers => new List<Player>();
        public string TacticalFormationName => "4-3-3";
        public int TacticalPressing => 58;
        public int TacticalTempo => 54;
        public int TacticalWidth => 52;
        public int TacticalDefensiveLine => 50;
        public int TacticalMentality => 55;
        public IReadOnlyList<string> StartingElevenPlayerIds => new List<string>();
        public ClubPlayerTacticalInstruction GetPlayerTacticalInstruction(string playerId) => null;
        public bool SetTacticalFormation(string formationName) => false;
        public bool SetTeamTactics(MatchTactics tactics) => false;
        public bool SetStartingEleven(IReadOnlyList<string> playerIds) => false;
        public bool SetPlayerTacticalInstruction(string playerId, MatchPlayerRole role, MatchPlayerFocus focus) => false;
        public ClubSeasonReport LastClubSeasonReport => null;
        public IReadOnlyList<PlayerCareerRankingEntry> CareerTopScorers => new List<PlayerCareerRankingEntry>();
        public IReadOnlyList<PlayerCareerRankingEntry> CareerTopAssists => new List<PlayerCareerRankingEntry>();
        public IReadOnlyList<PlayerCareerRankingEntry> CareerTopAppearances => new List<PlayerCareerRankingEntry>();
        public IReadOnlyList<PlayerCareerRankingEntry> CareerTopGoalkeeperSaves => new List<PlayerCareerRankingEntry>();
        public IReadOnlyList<PlayerCareerRankingEntry> CareerTopCleanSheets => new List<PlayerCareerRankingEntry>();
        public IReadOnlyList<PlayerCareerRankingEntry> CareerTopShots => new List<PlayerCareerRankingEntry>();
        public IReadOnlyList<PlayerCareerRankingEntry> CareerTopKeyPasses => new List<PlayerCareerRankingEntry>();
        public IReadOnlyList<PlayerCareerRankingEntry> CareerTopTackles => new List<PlayerCareerRankingEntry>();
        public IReadOnlyList<PlayerCareerRankingEntry> CareerTopRatedPlayers => new List<PlayerCareerRankingEntry>();
        public IReadOnlyList<Player> TransferTargets => new List<Player>();
        public IReadOnlyList<Player> FreeAgents => new List<Player>();
        public IReadOnlyList<TransferOffer> TransferOffers => new List<TransferOffer>();
        public IReadOnlyList<LoanAgreement> LoanAgreements => new List<LoanAgreement>();
        public IReadOnlyList<Player> LoanCandidates => new List<Player>();
        public IReadOnlyList<Tactiqon.Domain.Clubs.Club> LoanDestinations => new List<Tactiqon.Domain.Clubs.Club>();
        public string GetPlayerName(string playerId) => playerId;
        public bool ArrangePlayerLoan(string playerId, string borrowingClubId, int durationDays, long loanFee) => false;
        public bool RecallPlayerLoan(string loanId) => false;
        public bool CanRecallPlayerLoan(string loanId) => false;
        public bool ExtendPlayerLoan(string loanId, int additionalDays) => false;
        public bool CanExtendPlayerLoan(string loanId, int additionalDays) => false;
        public bool IsTransferWindowOpen => false;
        public string TransferWindowStatus => "Kariéra zatím není načtena";
        public string GetPlayerClubName(string playerId) => string.Empty;
        public bool MakeTransferOffer(string playerId, long addOnBonus = 0, int sellOnPercentage = 0, long offerFee = 0) => false;
        public bool SignFreeAgent(string playerId) => false;
        public bool CompleteAcceptedTransfer(string offerId) => false;
        public bool RespondToTransferOffer(string offerId, bool accept) => false;
        public IReadOnlyList<Player> U19Players => new List<Player>();
        public IReadOnlyList<Player> U15Players => new List<Player>();
        public IReadOnlyList<Player> BTeamPlayers => new List<Player>();
        public bool HasBTeam => false;
        public bool HasNextBTeamMatch => false;
        public bool HasNextU19Match => false;
        public bool HasNextU15Match => false;
        public string NextBTeamOpponent => string.Empty;
        public string NextU19Opponent => string.Empty;
        public string NextU15Opponent => string.Empty;
        public string NextBTeamMatchLabel => string.Empty;
        public string NextU19MatchLabel => string.Empty;
        public string NextU15MatchLabel => string.Empty;
        public void PlayNextBTeamMatch() { }
        public void PlayNextU19Match() { }
        public void PlayNextU15Match() { }
        public bool CanPromoteAcademyPlayer(string playerId) => false;
        public string GetAcademyPromotionLabel(string playerId) => "Povýšit";
        public int GetYouthCoachBonus(string playerId) => 0;
        public bool CanManagePlayerDevelopment(string playerId) => false;
        public bool SetPlayerTrainingFocus(string playerId, PlayerTrainingFocus focus) => false;
        public IReadOnlyList<Player> ScoutingTargets => new List<Player>();
        public IReadOnlyList<Tactiqon.Domain.Clubs.ClubStaffMember> Scouts => new List<Tactiqon.Domain.Clubs.ClubStaffMember>();
        public IReadOnlyList<Tactiqon.Domain.Clubs.ClubStaffMember> StaffMembers => new List<Tactiqon.Domain.Clubs.ClubStaffMember>();
        public bool HireStaff(Tactiqon.Domain.Clubs.StaffRole role) => false;
        public bool FireStaff(string staffId) => false;
        public IReadOnlyList<Tactiqon.Domain.Clubs.ScoutingReport> ScoutingReports => new List<Tactiqon.Domain.Clubs.ScoutingReport>();
        public bool HireScout() => false;
        public bool FireScout(string scoutId) => false;
        public bool ScoutPlayer(string playerId) => false;
        public Player SelectedPlayer => null;
        public IReadOnlyList<LeagueTableEntry> LeagueStandings => new List<LeagueTableEntry>();
        public bool HasNextMatchday => false;
        public string NextMatchdayLabel => "Kariéra zatím není načtena";
        public bool HasMatchPlayback => false;
        public bool MatchPlaybackIsComplete => false;
        public bool MatchPlaybackIsHalfTime => false;
        public int MatchPlaybackMinute => 0;
        public int MatchPlaybackSpeed => 1;
        public int MatchHomeGoals => 0;
        public int MatchAwayGoals => 0;
        public MatchTeamStatistics MatchHomeStatistics => null;
        public MatchTeamStatistics MatchAwayStatistics => null;
        public MatchMomentumReport MatchMomentum => null;
        public string MatchHomeName => string.Empty;
        public string MatchAwayName => string.Empty;
        public int LastMatchdayMatchCount => 0;
        public IReadOnlyList<MatchEvent> MatchPlaybackEvents => new List<MatchEvent>();
        public MatchPitchFrame LivePitchFrame => null;
        public Texture MatchPitchTexture => null;
        public void AttachMatchPitchPresentation(MatchPitchPresentationDriver driver, RenderTexture target) { }
        public void SetMatchPitchCameraMode(MatchPitchCameraMode mode) { }
        public void SetMatchPitchPresentationVisible(bool visible) { }
        public MatchDebrief MatchDebrief => null;
        public bool ManagedMatchTeamIsHome => false;
        public IReadOnlyList<MatchPlayerPerformance> MatchPlayerPerformances =>
            Array.Empty<MatchPlayerPerformance>();
        public IReadOnlyList<Player> MatchSubstitutionOutOptions => new List<Player>();
        public IReadOnlyList<Player> MatchSubstitutionInOptions => new List<Player>();
        public IReadOnlyList<PlannedSubstitution> MatchPlannedSubstitutions =>
            Array.Empty<PlannedSubstitution>();
        public int MatchSubstitutionWindowsUsed => 0;
        public int MatchNextSubstitutionMinute => 0;
        public bool MatchCanScheduleSubstitution => false;
        public IReadOnlyList<Player> MatchInstructionPlayers => new List<Player>();
        public string SelectedMatchInstructionPlayerId => null;
        public MatchPlayerInstruction GetMatchPlayerInstruction(string playerId) => null;
        public void SelectMatchInstructionPlayer(string playerId) { }
        public void QueueMatchSubstitution(string playerOffId, string playerOnId) { }
        public void ApplyMatchPlayerInstruction(string playerId, MatchPlayerRole role, MatchPlayerFocus focus) { }
        public void PlayNextMatchday() { }
        public void AdvanceMatchPlayback(double realSeconds) { }
        public void ContinueAfterHalfTime() { }
        public void SetMatchPlaybackSpeed(int multiplier) { }
        public void ApplyMatchTactics(MatchTactics tactics) { }
        public string GetClubName(string clubId) => clubId;
        public void SelectPlayer(string playerId) { }
        public bool PromoteAcademyPlayer(string playerId) => false;
    }
}