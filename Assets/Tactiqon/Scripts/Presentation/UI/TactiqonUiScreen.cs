using System;
using System.Linq;
using UnityEngine.UIElements;
using Tactiqon.Domain.Players;
using Tactiqon.Domain.Clubs;
using Tactiqon.Simulation.Matches;

namespace Tactiqon.Presentation.UI
{
    internal enum TactiqonScreen
    {
        Home, Squad, PlayerDetail, Tactics, Matches, Transfers, Academy, Finances, Competitions, Statistics, Club, Settings
    }

    internal static class TactiqonUiScreenBuilder
    {
        public static VisualElement Build(TactiqonScreen screen, ITactiqonUiDataSource data, Action<TactiqonScreen> navigate)
        {
            var page = new VisualElement();
            TactiqonUiTheme.StyleScreen(page);
            switch (screen)
            {
                case TactiqonScreen.Home: BuildHome(page, data, navigate); break;
                case TactiqonScreen.Squad: BuildSquad(page, data, navigate); break;
                case TactiqonScreen.PlayerDetail: BuildPlayerDetail(page, data, navigate); break;
                case TactiqonScreen.Tactics: BuildTactics(page, navigate); break;
                case TactiqonScreen.Matches: BuildMatches(page, data, navigate); break;
                case TactiqonScreen.Transfers: BuildTransfers(page, navigate); break;
                case TactiqonScreen.Academy: BuildSimple(page, "Akademie", "U19 • U15 • rozvoj talentů", "Přehled akademie", "Tréninkový plán", "Mladí hráči"); break;
                case TactiqonScreen.Finances: BuildFinances(page, data); break;
                case TactiqonScreen.Competitions: BuildCompetitions(page, data); break;
                case TactiqonScreen.Statistics: BuildStatistics(page, data); break;
                case TactiqonScreen.Club: BuildClub(page, data); break;
                case TactiqonScreen.Settings: BuildSimple(page, "Nastavení", "Ovládání a vzhled hry", "Grafika a zvuk", "Jazyk", "Nastavení ovládání"); break;
            }
            return page;
        }

        private static void BuildHome(VisualElement page, ITactiqonUiDataSource data, Action<TactiqonScreen> navigate)
        {
            page.Add(TactiqonUiTheme.Heading("Klubový přehled", 25));
            page.Add(TactiqonUiTheme.MutedLabel(data.SeasonLabel + "  •  " + data.CompetitionName));
            var hero = Card();
            hero.style.backgroundColor = TactiqonUiTheme.SurfaceRaised;
            hero.Add(TactiqonUiTheme.Heading(data.ClubName, 23));
            hero.Add(TactiqonUiTheme.MutedLabel("SEZÓNNÍ CÍL  •  Umístit se mezi nejlepšími"));
            var stats = TactiqonUiTheme.Row();
            stats.Add(Metric(data.LeaguePosition > 0 ? data.LeaguePosition.ToString() + "." : "—", "Pozice v lize"));
            stats.Add(Metric(data.LeaguePoints.ToString(), "Bodů"));
            stats.Add(Metric((data.ClubBalance / 1000000m).ToString("0.00") + " mil. €", "Finance"));
            hero.Add(stats);
            page.Add(hero);

            var match = Card(true);
            match.Add(TactiqonUiTheme.MutedLabel("DALŠÍ ZÁPAS"));
            match.Add(TactiqonUiTheme.Heading(data.ClubName + "  vs  " + data.NextOpponent, 18));
            match.Add(TactiqonUiTheme.MutedLabel(data.NextMatchLabel));
            match.Add(TactiqonUiTheme.ActionButton("Otevřít zápasový hub", () => navigate(TactiqonScreen.Matches), true));
            page.Add(match);

            page.Add(TactiqonUiTheme.Heading("Rychlý přístup", 18));
            var shortcuts = TactiqonUiTheme.Row();
            AddShortcut(shortcuts, "Soupiska", () => navigate(TactiqonScreen.Squad));
            AddShortcut(shortcuts, "Taktika", () => navigate(TactiqonScreen.Tactics));
            AddShortcut(shortcuts, "Přestupy", () => navigate(TactiqonScreen.Transfers));
            AddShortcut(shortcuts, "Akademie", () => navigate(TactiqonScreen.Academy));
            page.Add(shortcuts);

            page.Add(TactiqonUiTheme.Heading("Všechna oddělení", 18));
            var departments = TactiqonUiTheme.Row();
            AddShortcut(departments, "Finance", () => navigate(TactiqonScreen.Finances));
            AddShortcut(departments, "Soutěže", () => navigate(TactiqonScreen.Competitions));
            AddShortcut(departments, "Statistiky", () => navigate(TactiqonScreen.Statistics));
            AddShortcut(departments, "Nastavení", () => navigate(TactiqonScreen.Settings));
            page.Add(departments);
            var notice = Card();
            notice.Add(TactiqonUiTheme.Heading("Manažerská schránka", 16));
            notice.Add(TactiqonUiTheme.MutedLabel("Novinky, úkoly vedení a důležitá upozornění se zobrazí zde."));
            page.Add(notice);
        }

        private static void BuildSquad(VisualElement page, ITactiqonUiDataSource data, Action<TactiqonScreen> navigate)
        {
            page.Add(TactiqonUiTheme.Heading("Soupiska", 25));
            page.Add(TactiqonUiTheme.MutedLabel(data.ClubName + " • A-tým • " + data.FirstTeamPlayers.Count + " hráčů"));
            if (data.FirstTeamPlayers.Count == 0)
            {
                page.Add(TactiqonUiTheme.MutedLabel("Soupiska zatím není dostupná."));
                return;
            }

            var card = Card();
            foreach (Player player in data.FirstTeamPlayers.OrderBy(item => item.PrimaryPosition).ThenBy(item => item.FullName))
                AddPlayer(card, player, () =>
                {
                    data.SelectPlayer(player.Id);
                    navigate(TactiqonScreen.PlayerDetail);
                });
            page.Add(card);
            page.Add(TactiqonUiTheme.ActionButton("Otevřít taktiku a sestavu", () => navigate(TactiqonScreen.Tactics), true));
        }

        private static void BuildPlayerDetail(VisualElement page, ITactiqonUiDataSource data, Action<TactiqonScreen> navigate)
        {
            Player player = data.SelectedPlayer;
            page.Add(TactiqonUiTheme.Heading("Profil hráče", 25));
            if (player == null)
            {
                page.Add(TactiqonUiTheme.MutedLabel("Vyber hráče ze soupisky."));
                page.Add(TactiqonUiTheme.ActionButton("Zpět na soupisku", () => navigate(TactiqonScreen.Squad), true));
                return;
            }

            int overall = Overall(player);
            var hero = Card(true);
            hero.Add(TactiqonUiTheme.Heading(player.FullName, 23));
            hero.Add(TactiqonUiTheme.MutedLabel(PositionName(player.PrimaryPosition) + " • " + player.Age + " let"));
            var metrics = TactiqonUiTheme.Row();
            metrics.Add(Metric(overall.ToString(), "Celkové hodnocení"));
            metrics.Add(Metric(player.Condition.Fitness + " %", "Kondice"));
            metrics.Add(Metric(player.Condition.Morale + " %", "Morálka"));
            hero.Add(metrics);
            hero.Add(TactiqonUiTheme.MutedLabel(player.Condition.IsInjured
                ? "Zraněný • zbývá " + player.Condition.InjuryDaysRemaining + " dní"
                : player.Condition.IsMatchFit ? "Připraven k zápasu" : "Není plně připraven"));
            page.Add(hero);

            var attributes = Card();
            attributes.Add(TactiqonUiTheme.Heading("Hráčské atributy", 17));
            attributes.Add(TactiqonUiTheme.MutedLabel("Rychlost " + player.Attributes.Pace +
                " • Střelba " + player.Attributes.Shooting + " • Přihrávky " + player.Attributes.Passing));
            attributes.Add(TactiqonUiTheme.MutedLabel("Technika " + player.Attributes.Technique +
                " • Obrana " + player.Attributes.Defending + " • Fyzická síla " + player.Attributes.Physical));
            attributes.Add(TactiqonUiTheme.MutedLabel("Výdrž " + player.Attributes.Stamina));
            page.Add(attributes);

            var contract = Card();
            contract.Add(TactiqonUiTheme.Heading("Smlouva", 17));
            contract.Add(TactiqonUiTheme.MutedLabel("Od " + player.Contract.StartDate.ToString("dd.MM.yyyy") +
                " do " + player.Contract.EndDate.ToString("dd.MM.yyyy")));
            contract.Add(TactiqonUiTheme.MutedLabel("Mzda: " + player.Contract.WeeklyWage.ToString("N0") + " € / týden"));
            contract.Add(TactiqonUiTheme.MutedLabel("Odhadovaná hodnota: " +
                Tactiqon.Application.Transfers.TransferMarket.EstimateMarketValue(player).ToString("N0") + " €"));
            page.Add(contract);

            var history = Card();
            history.Add(TactiqonUiTheme.Heading("Kariérní statistiky", 17));
            history.Add(TactiqonUiTheme.MutedLabel("Zápasy " + player.CareerHistory.MatchesPlayed +
                " • Minuty " + player.CareerHistory.MinutesPlayed + " • Góly " + player.CareerHistory.Goals +
                " • Asistence " + player.CareerHistory.Assists));
            history.Add(TactiqonUiTheme.MutedLabel("Průměrná známka " + player.CareerHistory.AverageRating.ToString("0.00") +
                " • Přestupy " + player.TransferCount));
            page.Add(history);
            page.Add(TactiqonUiTheme.ActionButton("Zpět na soupisku", () => navigate(TactiqonScreen.Squad), true));
        }

        private static void BuildFinances(VisualElement page, ITactiqonUiDataSource data)
        {
            page.Add(TactiqonUiTheme.Heading("Finance klubu", 25));
            page.Add(TactiqonUiTheme.MutedLabel("Aktuální stav financí a skutečně zaúčtované transakce"));
            var overview = Card(true);
            overview.Add(TactiqonUiTheme.Heading((data.ClubBalance / 1000000m).ToString("0.00") + " mil. €", 24));
            overview.Add(TactiqonUiTheme.MutedLabel("Zůstatek na účtu"));
            var metrics = TactiqonUiTheme.Row();
            metrics.Add(Metric((data.TransferBudget / 1000000m).ToString("0.00") + " mil.", "Přestupový rozpočet"));
            metrics.Add(Metric((data.WeeklyWageTotal / 1000m).ToString("0.0") + " tis.", "Týdenní mzdy"));
            overview.Add(metrics);
            overview.Add(TactiqonUiTheme.MutedLabel("Mzdový limit: " + data.WeeklyWageBudget.ToString("N0") + " € / týden"));
            page.Add(overview);

            page.Add(TactiqonUiTheme.Heading("Poslední transakce", 18));
            if (data.RecentTransactions.Count == 0)
            {
                page.Add(TactiqonUiTheme.MutedLabel("Zatím nebyly zaúčtovány žádné transakce."));
                return;
            }

            var transactions = Card();
            foreach (FinancialTransaction transaction in data.RecentTransactions)
            {
                var row = TactiqonUiTheme.Row();
                var description = new VisualElement();
                description.style.flexGrow = 1;
                description.Add(TactiqonUiTheme.Heading(transaction.Description, 14));
                description.Add(TactiqonUiTheme.MutedLabel(transaction.Date.ToString("dd.MM.yyyy") + " • " + TransactionName(transaction.Type)));
                var amount = new Label(transaction.Amount.ToString("N0") + " €");
                amount.style.color = IsIncome(transaction.Type) ? TactiqonUiTheme.Green : TactiqonUiTheme.Orange;
                row.Add(description);
                row.Add(amount);
                transactions.Add(row);
            }
            page.Add(transactions);
        }

        private static void BuildClub(VisualElement page, ITactiqonUiDataSource data)
        {
            page.Add(TactiqonUiTheme.Heading("Klub", 25));
            var stadium = Card(true);
            stadium.Add(TactiqonUiTheme.Heading(data.StadiumName, 19));
            stadium.Add(TactiqonUiTheme.MutedLabel("Kapacita " + data.StadiumCapacity.ToString("N0") +
                " míst • stav " + data.StadiumCondition + " %"));
            page.Add(stadium);
            var supporters = Card();
            supporters.Add(TactiqonUiTheme.Heading("Fanoušci", 17));
            supporters.Add(TactiqonUiTheme.MutedLabel("Základna " + data.SupporterBase.ToString("N0") +
                " • nálada " + data.SupporterMood + " %"));
            supporters.Add(TactiqonUiTheme.MutedLabel("Reputace klubu " + data.ClubReputation + " / 100"));
            page.Add(supporters);
        }

        private static void BuildStatistics(VisualElement page, ITactiqonUiDataSource data)
        {
            page.Add(TactiqonUiTheme.Heading("Statistiky", 25));
            page.Add(TactiqonUiTheme.MutedLabel("Aktuální kariérní statistiky hráčů A-týmu"));
            var scorers = data.FirstTeamPlayers.OrderByDescending(player => player.CareerHistory.Goals)
                .ThenByDescending(player => player.CareerHistory.Assists).Take(10).ToList();
            var card = Card();
            card.Add(TactiqonUiTheme.Heading("Nejlepší střelci", 17));
            foreach (Player player in scorers)
            {
                var row = TactiqonUiTheme.Row();
                var name = new Label(player.FullName);
                name.style.flexGrow = 1;
                name.style.color = TactiqonUiTheme.Text;
                var goals = new Label(player.CareerHistory.Goals + " G  •  " + player.CareerHistory.Assists + " A");
                goals.style.color = TactiqonUiTheme.Orange;
                row.Add(name);
                row.Add(goals);
                card.Add(row);
            }
            page.Add(card);
            page.Add(TactiqonUiTheme.MutedLabel("Statistiky se budou průběžně doplňovat po odehraných zápasech."));
        }

        private static string TransactionName(FinancialTransactionType type)
        {
            switch (type)
            {
                case FinancialTransactionType.TransferIncome: return "Příjem z přestupu";
                case FinancialTransactionType.TransferExpense: return "Přestupový výdaj";
                case FinancialTransactionType.WagePayment: return "Výplaty hráčů a zaměstnanců";
                case FinancialTransactionType.StaffWage: return "Mzdy zaměstnanců";
                case FinancialTransactionType.Sponsorship: return "Sponzoring";
                case FinancialTransactionType.PrizeMoney: return "Odměna";
                case FinancialTransactionType.OtherIncome: return "Ostatní příjem";
                default: return "Ostatní výdaj";
            }
        }

        private static bool IsIncome(FinancialTransactionType type)
        {
            return type == FinancialTransactionType.TransferIncome ||
                type == FinancialTransactionType.Sponsorship ||
                type == FinancialTransactionType.PrizeMoney ||
                type == FinancialTransactionType.OtherIncome;
        }

        private static void BuildCompetitions(VisualElement page, ITactiqonUiDataSource data)
        {
            page.Add(TactiqonUiTheme.Heading("Soutěže", 25));
            page.Add(TactiqonUiTheme.MutedLabel(data.CompetitionName + " • aktuální tabulka"));
            var table = Card();
            int position = 1;
            foreach (var entry in data.LeagueStandings.Take(16))
            {
                var row = TactiqonUiTheme.Row();
                var name = new Label(position + ".  " + data.GetClubName(entry.ClubId));
                name.style.flexGrow = 1;
                name.style.color = TactiqonUiTheme.Text;
                var record = new Label(entry.Played + "   " + entry.Points + " b.");
                record.style.color = TactiqonUiTheme.Orange;
                row.Add(name);
                row.Add(record);
                table.Add(row);
                position++;
            }
            page.Add(table);
            page.Add(TactiqonUiTheme.MutedLabel("Tabulka se bude měnit po odehrání jednotlivých kol."));
        }

        private static void BuildTactics(VisualElement page, Action<TactiqonScreen> navigate)
        {
            page.Add(TactiqonUiTheme.Heading("Taktika", 25));
            page.Add(TactiqonUiTheme.MutedLabel("Rozestavení a týmové pokyny"));
            var pitch = Card(true);
            pitch.Add(TactiqonUiTheme.Heading("4 – 3 – 3", 22));
            pitch.Add(TactiqonUiTheme.MutedLabel("Náhled rozestavení • 11 hráčů"));
            pitch.Add(TactiqonUiTheme.Heading("●       ●       ●", 22));
            pitch.Add(TactiqonUiTheme.Heading("   ●      ●      ●", 22));
            pitch.Add(TactiqonUiTheme.Heading("●    ●        ●    ●", 22));
            pitch.Add(TactiqonUiTheme.Heading("             ◉", 22));
            page.Add(pitch);
            var controls = Card();
            controls.Add(TactiqonUiTheme.Heading("Týmové pokyny", 17));
            controls.Add(TactiqonUiTheme.MutedLabel("Presink: vysoký  •  Tempo: vyvážené"));
            controls.Add(TactiqonUiTheme.MutedLabel("Šířka: standardní  •  Obranná linie: střední"));
            page.Add(controls);
            page.Add(TactiqonUiTheme.ActionButton("Zpět na soupisku", () => navigate(TactiqonScreen.Squad)));
        }

        private static void BuildMatches(VisualElement page, ITactiqonUiDataSource data, Action<TactiqonScreen> navigate)
        {
            page.Add(TactiqonUiTheme.Heading("Zápasy", 25));
            page.Add(TactiqonUiTheme.MutedLabel(data.CompetitionName + " • " + data.SeasonLabel));

            if (!data.HasMatchPlayback)
            {
                var upcoming = Card(true);
                upcoming.Add(TactiqonUiTheme.MutedLabel("NÁSLEDUJÍCÍ UTKÁNÍ"));
                upcoming.Add(TactiqonUiTheme.Heading(data.ClubName + "  –  " + data.NextOpponent, 20));
                upcoming.Add(TactiqonUiTheme.MutedLabel(data.NextMatchLabel));
                if (data.HasNextMatchday)
                {
                    upcoming.Add(TactiqonUiTheme.ActionButton("Odehrát celé ligové kolo", () =>
                    {
                        data.PlayNextMatchday();
                        navigate(TactiqonScreen.Matches);
                    }, true));
                    upcoming.Add(TactiqonUiTheme.MutedLabel(
                        "Simulují se také ostatní zápasy stejného kola ve všech ligách. Výsledky se zapíší do tabulek a statistik."));
                }
                else
                {
                    upcoming.Add(TactiqonUiTheme.MutedLabel("Všechna ligová utkání této sezony jsou odehrána."));
                }
                page.Add(upcoming);
            }
            else
            {
                var pitchMarkers = new System.Collections.Generic.Dictionary<string, VisualElement>();
                VisualElement pitchBall = null;
                Label scoreLabel = null;
                Label phaseLabel = null;
                Label homeShotsLabel = null;
                Label awayShotsLabel = null;
                Label homePossessionLabel = null;
                Label awayPossessionLabel = null;
                Label momentumLabel = null;
                Button autoPlaybackButton = null;
                bool autoPlaybackRunning = false;
                var match = Card(true);
                match.Add(TactiqonUiTheme.MutedLabel("ZÁPASOVÝ PŘENOS"));
                match.Add(TactiqonUiTheme.Heading(data.MatchHomeName + "  –  " + data.MatchAwayName, 18));
                scoreLabel = new Label(data.MatchHomeGoals + " : " + data.MatchAwayGoals);
                scoreLabel.style.fontSize = 36;
                scoreLabel.style.unityFontStyleAndWeight = UnityEngine.FontStyle.Bold;
                scoreLabel.style.color = TactiqonUiTheme.Orange;
                scoreLabel.style.marginTop = 4;
                scoreLabel.style.marginBottom = 4;
                match.Add(scoreLabel);

                string phase = data.MatchPlaybackIsComplete ? "KONEC ZÁPASU" :
                    data.MatchPlaybackIsHalfTime ? "POLOČAS" : data.MatchPlaybackMinute + ". MINUTA";
                phaseLabel = TactiqonUiTheme.MutedLabel(phase + "  •  " + data.MatchPlaybackMinute + " / 90");
                match.Add(phaseLabel);
                match.Add(TactiqonUiTheme.MutedLabel("Odehráno zápasů v tomto světovém kole: " +
                    data.LastMatchdayMatchCount));

                if (data.LivePitchFrame != null)
                {
                    var pitchCard = Card(true);
                    pitchCard.Add(TactiqonUiTheme.MutedLabel("ŽIVÉ ROZESTAVENÍ • POHLED NA HŘIŠTĚ"));
                    var pitch = new VisualElement();
                    pitch.style.position = Position.Relative;
                    pitch.style.height = 190;
                    pitch.style.backgroundColor = new UnityEngine.Color(0.10f, 0.34f, 0.19f, 1f);
                    pitch.style.borderTopWidth = 1;
                    pitch.style.borderBottomWidth = 1;
                    pitch.style.borderLeftWidth = 1;
                    pitch.style.borderRightWidth = 1;
                    pitch.style.borderTopColor = new UnityEngine.Color(0.82f, 0.91f, 0.82f, 0.9f);
                    pitch.style.borderBottomColor = pitch.style.borderTopColor.value;
                    pitch.style.borderLeftColor = pitch.style.borderTopColor.value;
                    pitch.style.borderRightColor = pitch.style.borderTopColor.value;

                    var halfway = new VisualElement();
                    halfway.style.position = Position.Absolute;
                    halfway.style.left = Length.Percent(50);
                    halfway.style.top = 0;
                    halfway.style.bottom = 0;
                    halfway.style.width = 1;
                    halfway.style.backgroundColor = new UnityEngine.Color(1, 1, 1, 0.7f);
                    pitch.Add(halfway);

                    var centre = new VisualElement();
                    centre.style.position = Position.Absolute;
                    centre.style.left = Length.Percent(40);
                    centre.style.top = Length.Percent(24);
                    centre.style.width = Length.Percent(20);
                    centre.style.height = Length.Percent(52);
                    centre.style.borderTopWidth = 1;
                    centre.style.borderBottomWidth = 1;
                    centre.style.borderLeftWidth = 1;
                    centre.style.borderRightWidth = 1;
                    centre.style.borderTopColor = new UnityEngine.Color(1, 1, 1, 0.65f);
                    centre.style.borderBottomColor = centre.style.borderTopColor.value;
                    centre.style.borderLeftColor = centre.style.borderTopColor.value;
                    centre.style.borderRightColor = centre.style.borderTopColor.value;
                    centre.style.borderTopLeftRadius = 999;
                    centre.style.borderTopRightRadius = 999;
                    centre.style.borderBottomLeftRadius = 999;
                    centre.style.borderBottomRightRadius = 999;
                    pitch.Add(centre);

                    foreach (var player in data.LivePitchFrame.Players)
                    {
                        var marker = new VisualElement();
                        marker.tooltip = player.PlayerName;
                        marker.style.position = Position.Absolute;
                        marker.style.left = Length.Percent(player.Position.X * 100f);
                        marker.style.top = Length.Percent(player.Position.Y * 100f);
                        marker.style.width = 12;
                        marker.style.height = 12;
                        marker.style.marginLeft = -6;
                        marker.style.marginTop = -6;
                        marker.style.display = player.IsOnPitch ? DisplayStyle.Flex : DisplayStyle.None;
                        marker.style.backgroundColor = player.IsHome
                            ? TactiqonUiTheme.Orange : new UnityEngine.Color(0.20f, 0.62f, 0.98f, 1f);
                        marker.style.borderTopLeftRadius = 50;
                        marker.style.borderTopRightRadius = 50;
                        marker.style.borderBottomLeftRadius = 50;
                        marker.style.borderBottomRightRadius = 50;
                        marker.style.borderTopWidth = 1;
                        marker.style.borderBottomWidth = 1;
                        marker.style.borderLeftWidth = 1;
                        marker.style.borderRightWidth = 1;
                        marker.style.borderTopColor = UnityEngine.Color.white;
                        marker.style.borderBottomColor = UnityEngine.Color.white;
                        marker.style.borderLeftColor = UnityEngine.Color.white;
                        marker.style.borderRightColor = UnityEngine.Color.white;
                        pitch.Add(marker);
                        pitchMarkers[player.PlayerId] = marker;
                    }

                    pitchBall = new VisualElement();
                    pitchBall.style.position = Position.Absolute;
                    pitchBall.style.left = Length.Percent(data.LivePitchFrame.Ball.X * 100f);
                    pitchBall.style.top = Length.Percent(data.LivePitchFrame.Ball.Y * 100f);
                    pitchBall.style.width = 7;
                    pitchBall.style.height = 7;
                    pitchBall.style.marginLeft = -3;
                    pitchBall.style.marginTop = -3;
                    pitchBall.style.backgroundColor = UnityEngine.Color.white;
                    pitchBall.style.borderTopLeftRadius = 50;
                    pitchBall.style.borderTopRightRadius = 50;
                    pitchBall.style.borderBottomLeftRadius = 50;
                    pitchBall.style.borderBottomRightRadius = 50;
                    pitch.Add(pitchBall);
                    pitchCard.Add(pitch);
                    page.Add(pitchCard);
                }

                if (data.MatchHomeStatistics != null && data.MatchAwayStatistics != null)
                {
                    match.Add(TactiqonUiTheme.MutedLabel("ŽIVÉ STATISTIKY"));
                    var matchStats = TactiqonUiTheme.Row();
                    matchStats.style.flexDirection = FlexDirection.Column;
                    homeShotsLabel = TactiqonUiTheme.MutedLabel(data.MatchHomeStatistics.Shots +
                        " střel • " + data.MatchHomeStatistics.ShotsOnTarget + " na branku");
                    awayShotsLabel = TactiqonUiTheme.MutedLabel(data.MatchAwayStatistics.Shots +
                        " střel • " + data.MatchAwayStatistics.ShotsOnTarget + " na branku");
                    homePossessionLabel = TactiqonUiTheme.MutedLabel(data.MatchHomeStatistics.Possession +
                        " % držení • " + PassingAccuracy(data.MatchHomeStatistics).ToString("0.0") + " % přihrávek");
                    awayPossessionLabel = TactiqonUiTheme.MutedLabel(data.MatchAwayStatistics.Possession +
                        " % držení • " + PassingAccuracy(data.MatchAwayStatistics).ToString("0.0") + " % přihrávek");
                    matchStats.Add(homeShotsLabel);
                    matchStats.Add(awayShotsLabel);
                    matchStats.Add(homePossessionLabel);
                    matchStats.Add(awayPossessionLabel);
                    match.Add(matchStats);

                    momentumLabel = TactiqonUiTheme.MutedLabel(string.Empty);
                    momentumLabel.style.marginTop = 6;
                    match.Add(momentumLabel);
                    UpdateLiveMatchAnalysis(data, homeShotsLabel, awayShotsLabel,
                        homePossessionLabel, awayPossessionLabel, momentumLabel);
                }

                if (data.MatchPlaybackIsHalfTime)
                {
                    match.Add(TactiqonUiTheme.ActionButton("Pokračovat do 2. poločasu", () =>
                    {
                        data.ContinueAfterHalfTime();
                        navigate(TactiqonScreen.Matches);
                    }, true));
                }
                else if (data.MatchPlaybackIsComplete)
                {
                    match.Add(TactiqonUiTheme.MutedLabel("Konečný výsledek je již zapsán do ligové tabulky a kariérních statistik."));
                    if (data.MatchDebrief != null)
                    {
                        MatchDebrief debrief = data.MatchDebrief;
                        MatchPostMatchReport summary = debrief.Summary;
                        var debriefCard = Card(true);
                        debriefCard.Add(TactiqonUiTheme.Heading("Pozápasové hodnocení", 18));
                        if (summary.PlayerOfTheMatch != null)
                        {
                            debriefCard.Add(TactiqonUiTheme.MutedLabel("HRÁČ ZÁPASU"));
                            debriefCard.Add(TactiqonUiTheme.Heading(summary.PlayerOfTheMatch.Player.FullName +
                                "  •  " + summary.PlayerOfTheMatch.Rating.ToString("0.0"), 20));
                        }
                        var summaryMetrics = TactiqonUiTheme.Row();
                        summaryMetrics.Add(Metric(summary.TotalShots.ToString(), "Střely"));
                        summaryMetrics.Add(Metric(summary.TotalShotsOnTarget.ToString(), "Na branku"));
                        summaryMetrics.Add(Metric(summary.PassAccuracy.ToString("0.0") + " %", "Přesnost přihrávek"));
                        summaryMetrics.Add(Metric(summary.TotalSubstitutions.ToString(), "Střídání"));
                        debriefCard.Add(summaryMetrics);
                        debriefCard.Add(TactiqonUiTheme.MutedLabel("Nejlepší výkony"));
                        foreach (MatchPlayerPerformance performer in summary.TopPerformers)
                        {
                            var performerRow = TactiqonUiTheme.Row();
                            performerRow.Add(TactiqonUiTheme.MutedLabel(performer.Rating.ToString("0.0")));
                            var performerName = new Label(performer.Player.FullName +
                                "  •  " + performer.Goals + " G  /  " + performer.Assists + " A");
                            performerName.style.color = TactiqonUiTheme.Text;
                            performerName.style.flexGrow = 1;
                            performerRow.Add(performerName);
                            performerRow.Add(TactiqonUiTheme.MutedLabel(performer.MinutesPlayed + "'"));
                            debriefCard.Add(performerRow);
                        }
                        match.Add(debriefCard);

                        var teamDebrief = Card();
                        teamDebrief.Add(TactiqonUiTheme.Heading("Týmová analýza", 17));
                        teamDebrief.Add(TactiqonUiTheme.MutedLabel(data.MatchHomeName + "  •  " +
                            debrief.Home.Statistics.Shots + " střel  •  " +
                            debrief.Home.Statistics.Possession + " % držení  •  " +
                            debrief.Home.PassAccuracy.ToString("0.0") + " % přihrávek"));
                        teamDebrief.Add(TactiqonUiTheme.MutedLabel(data.MatchAwayName + "  •  " +
                            debrief.Away.Statistics.Shots + " střel  •  " +
                            debrief.Away.Statistics.Possession + " % držení  •  " +
                            debrief.Away.PassAccuracy.ToString("0.0") + " % přihrávek"));
                        teamDebrief.Add(TactiqonUiTheme.MutedLabel("Klíčové momenty"));
                        foreach (MatchEvent keyEvent in summary.KeyEvents.Take(8))
                        {
                            teamDebrief.Add(TactiqonUiTheme.MutedLabel(keyEvent.Minute + "'  •  " +
                                keyEvent.Description));
                        }
                        match.Add(teamDebrief);
                    }
                    if (data.HasNextMatchday)
                    {
                        match.Add(TactiqonUiTheme.ActionButton("Přejít na další ligové kolo", () =>
                        {
                            data.PlayNextMatchday();
                            navigate(TactiqonScreen.Matches);
                        }, true));
                    }
                    else
                    {
                        match.Add(TactiqonUiTheme.MutedLabel("Sezona v této soutěži je dokončena."));
                    }
                }
                else
                {
                    var speeds = TactiqonUiTheme.Row();
                    speeds.Add(TactiqonUiTheme.ActionButton("1×", () =>
                    {
                        data.SetMatchPlaybackSpeed(1);
                        navigate(TactiqonScreen.Matches);
                    }, data.MatchPlaybackSpeed == 1));
                    speeds.Add(TactiqonUiTheme.ActionButton("2×", () =>
                    {
                        data.SetMatchPlaybackSpeed(2);
                        navigate(TactiqonScreen.Matches);
                    }, data.MatchPlaybackSpeed == 2));
                    speeds.Add(TactiqonUiTheme.ActionButton("3×", () =>
                    {
                        data.SetMatchPlaybackSpeed(3);
                        navigate(TactiqonScreen.Matches);
                    }, data.MatchPlaybackSpeed == 3));
                    match.Add(speeds);
                    match.Add(TactiqonUiTheme.ActionButton("Posunout o 5 minut", () =>
                    {
                        data.AdvanceMatchPlayback(10.0 / data.MatchPlaybackSpeed);
                        navigate(TactiqonScreen.Matches);
                    }, true));
                    autoPlaybackButton = TactiqonUiTheme.ActionButton("▶ Spustit automatický přenos", () =>
                    {
                        if (data.MatchPlaybackIsHalfTime)
                            data.ContinueAfterHalfTime();
                        autoPlaybackRunning = !autoPlaybackRunning;
                        autoPlaybackButton.text = autoPlaybackRunning
                            ? "⏸ Pozastavit přenos" : "▶ Pokračovat v přenosu";
                    });
                    match.Add(autoPlaybackButton);
                    var decisions = Card();
                    decisions.Add(TactiqonUiTheme.Heading("Manažerské pokyny", 16));
                    decisions.Add(TactiqonUiTheme.MutedLabel("Změny se projeví od následující herní minuty."));
                    decisions.Add(TactiqonUiTheme.ActionButton("Vysoký presink a rychlé tempo", () =>
                    {
                        data.ApplyMatchTactics(new Tactiqon.Simulation.Matches.MatchTactics(
                            pressing: 72, tempo: 68, width: 62, defensiveLine: 61, mentality: 66));
                        navigate(TactiqonScreen.Matches);
                    }));
                    decisions.Add(TactiqonUiTheme.ActionButton("Kompaktní defenzivní blok", () =>
                    {
                        data.ApplyMatchTactics(new Tactiqon.Simulation.Matches.MatchTactics(
                            pressing: 42, tempo: 44, width: 43, defensiveLine: 38, mentality: 34));
                        navigate(TactiqonScreen.Matches);
                    }));
                    match.Add(decisions);

                    match.Add(TactiqonUiTheme.MutedLabel("Přenos je řízen skutečnou minutovou simulací. O poločase se automaticky zastaví; výsledek se do tabulky zapíše až po závěrečném hvizdu."));
                }
                page.Add(match);

                if (!data.MatchPlaybackIsComplete)
                {
                    var management = Card();
                    management.Add(TactiqonUiTheme.Heading("Střídání", 16));
                    management.Add(TactiqonUiTheme.MutedLabel("Střídání se zařadí na nejbližší herní minutu."));
                    if (data.MatchSubstitutionOutOptions.Count > 0 && data.MatchSubstitutionInOptions.Count > 0)
                    {
                        var outgoing = data.MatchSubstitutionOutOptions.ToList();
                        var incoming = data.MatchSubstitutionInOptions.ToList();
                        var outgoingChoices = outgoing.Select(player => player.FullName + " • " +
                            PositionName(player.PrimaryPosition)).ToList();
                        var incomingChoices = incoming.Select(player => player.FullName + " • " +
                            PositionName(player.PrimaryPosition)).ToList();
                        var outgoingField = new DropdownField("Hráč ze hřiště", outgoingChoices, 0);
                        var incomingField = new DropdownField("Hráč z lavičky", incomingChoices, 0);
                        outgoingField.style.marginBottom = 6;
                        incomingField.style.marginBottom = 8;
                        management.Add(outgoingField);
                        management.Add(incomingField);
                        management.Add(TactiqonUiTheme.ActionButton("Potvrdit střídání", () =>
                        {
                            Player off = outgoing[outgoingField.index];
                            Player on = incoming[incomingField.index];
                            data.QueueMatchSubstitution(off.Id, on.Id);
                            navigate(TactiqonScreen.Matches);
                        }, true));
                    }
                    else
                    {
                        management.Add(TactiqonUiTheme.MutedLabel("Momentálně není k dispozici další platné střídání."));
                    }
                    page.Add(management);

                    var instructions = Card();
                    instructions.Add(TactiqonUiTheme.Heading("Individuální pokyny", 16));
                    instructions.Add(TactiqonUiTheme.MutedLabel("Změna role a herního zaměření vybraného hráče."));
                    if (data.MatchInstructionPlayers.Count > 0)
                    {
                        var instructionPlayers = data.MatchInstructionPlayers.ToList();
                        var playerChoices = instructionPlayers.Select(player => player.FullName).ToList();
                        var playerField = new DropdownField("Hráč", playerChoices, 0);
                        var roleLabels = new[] { "Brankář", "Stoper", "Krajní obránce", "Defenzivní záložník",
                            "Střední záložník", "Ofenzivní záložník", "Křídelník", "Útočník" };
                        var focusLabels = new[] { "Vyvážený", "Útočný", "Defenzivní", "Držet pozici", "Volný pohyb", "Presink" };
                        MatchPitchPlayerState selectedState = data.LivePitchFrame.Players
                            .FirstOrDefault(item => item.PlayerId == instructionPlayers[0].Id);
                        int roleIndex = selectedState == null ? 0 : (int)selectedState.Role;
                        int focusIndex = selectedState == null ? 0 : (int)selectedState.Focus;
                        var roleField = new DropdownField("Role", roleLabels.ToList(), roleIndex);
                        var focusField = new DropdownField("Zaměření", focusLabels.ToList(), focusIndex);
                        playerField.style.marginBottom = 6;
                        roleField.style.marginBottom = 6;
                        focusField.style.marginBottom = 8;
                        instructions.Add(playerField);
                        instructions.Add(roleField);
                        instructions.Add(focusField);
                        instructions.Add(TactiqonUiTheme.ActionButton("Uložit individuální pokyn", () =>
                        {
                            data.ApplyMatchPlayerInstruction(instructionPlayers[playerField.index].Id,
                                (MatchPlayerRole)roleField.index, (MatchPlayerFocus)focusField.index);
                            navigate(TactiqonScreen.Matches);
                        }, true));
                    }
                    else
                    {
                        instructions.Add(TactiqonUiTheme.MutedLabel("Žádný hráč není momentálně k dispozici."));
                    }
                    page.Add(instructions);

                }

                var timeline = Card();
                timeline.Add(TactiqonUiTheme.Heading("Časová osa utkání", 17));
                if (data.MatchPlaybackEvents.Count == 0)
                {
                    timeline.Add(TactiqonUiTheme.MutedLabel("Zatím bez zaznamenaných událostí."));
                }
                else
                {
                    foreach (MatchEvent item in data.MatchPlaybackEvents.Reverse().Take(10))
                    {
                        var eventRow = TactiqonUiTheme.Row();
                        var minute = new Label(item.Minute + "'");
                        minute.style.minWidth = 34;
                        minute.style.color = TactiqonUiTheme.Orange;
                        minute.style.unityFontStyleAndWeight = UnityEngine.FontStyle.Bold;
                        var description = new Label(item.Description);
                        description.style.flexGrow = 1;
                        description.style.whiteSpace = WhiteSpace.Normal;
                        description.style.color = TactiqonUiTheme.Text;
                        eventRow.Add(minute);
                        eventRow.Add(description);
                        timeline.Add(eventRow);
                    }
                }
                page.Add(timeline);
                int displayedEventCount = data.MatchPlaybackEvents.Count;

                if (autoPlaybackButton != null)
                {
                    page.schedule.Execute(() =>
                    {
                        if (!autoPlaybackRunning) return;
                        if (data.MatchPlaybackIsHalfTime)
                        {
                            autoPlaybackRunning = false;
                            autoPlaybackButton.text = "▶ Pokračovat po poločase";
                            phaseLabel.text = "POLOČAS  •  45 / 90";
                            return;
                        }
                        if (data.MatchPlaybackIsComplete)
                        {
                            autoPlaybackRunning = false;
                            navigate(TactiqonScreen.Matches);
                            return;
                        }

                        data.AdvanceMatchPlayback(0.2);
                        scoreLabel.text = data.MatchHomeGoals + " : " + data.MatchAwayGoals;
                        phaseLabel.text = data.MatchPlaybackMinute + ". MINUTA  •  " +
                            data.MatchPlaybackMinute + " / 90";
                        if (homeShotsLabel != null && awayShotsLabel != null &&
                            homePossessionLabel != null && awayPossessionLabel != null && momentumLabel != null)
                        {
                            UpdateLiveMatchAnalysis(data, homeShotsLabel, awayShotsLabel,
                                homePossessionLabel, awayPossessionLabel, momentumLabel);
                        }
                        if (data.MatchPlaybackEvents.Count != displayedEventCount)
                        {
                            displayedEventCount = data.MatchPlaybackEvents.Count;
                            timeline.Clear();
                            timeline.Add(TactiqonUiTheme.Heading("Časová osa utkání", 17));
                            foreach (MatchEvent item in data.MatchPlaybackEvents.Reverse().Take(10))
                            {
                                var eventRow = TactiqonUiTheme.Row();
                                var minute = new Label(item.Minute + "'");
                                minute.style.minWidth = 34;
                                minute.style.color = TactiqonUiTheme.Orange;
                                minute.style.unityFontStyleAndWeight = UnityEngine.FontStyle.Bold;
                                var description = new Label(item.Description);
                                description.style.flexGrow = 1;
                                description.style.whiteSpace = WhiteSpace.Normal;
                                description.style.color = TactiqonUiTheme.Text;
                                eventRow.Add(minute);
                                eventRow.Add(description);
                                timeline.Add(eventRow);
                            }
                        }
                        MatchPitchFrame frame = data.LivePitchFrame;
                        if (frame != null)
                        {
                            foreach (MatchPitchPlayerState player in frame.Players)
                            {
                                if (!pitchMarkers.TryGetValue(player.PlayerId, out VisualElement marker))
                                    continue;
                                marker.style.display = player.IsOnPitch ? DisplayStyle.Flex : DisplayStyle.None;
                                marker.style.left = Length.Percent(player.Position.X * 100f);
                                marker.style.top = Length.Percent(player.Position.Y * 100f);
                            }
                            if (pitchBall != null)
                            {
                                pitchBall.style.left = Length.Percent(frame.Ball.X * 100f);
                                pitchBall.style.top = Length.Percent(frame.Ball.Y * 100f);
                            }
                        }

                        if (data.MatchPlaybackIsHalfTime)
                        {
                            autoPlaybackRunning = false;
                            autoPlaybackButton.text = "▶ Pokračovat po poločase";
                            phaseLabel.text = "POLOČAS  •  45 / 90";
                        }
                        else if (data.MatchPlaybackIsComplete)
                        {
                            autoPlaybackRunning = false;
                            navigate(TactiqonScreen.Matches);
                        }
                    }).Every(100);
                }
            }

            var navigation = Card();
            navigation.Add(TactiqonUiTheme.Heading("Další přehledy", 17));
            navigation.Add(TactiqonUiTheme.ActionButton("Předzápasová taktika", () => navigate(TactiqonScreen.Tactics)));
            navigation.Add(TactiqonUiTheme.ActionButton("Ligová tabulka", () => navigate(TactiqonScreen.Competitions)));
            navigation.Add(TactiqonUiTheme.ActionButton("Statistiky hráčů", () => navigate(TactiqonScreen.Statistics)));
            page.Add(navigation);
        }

        private static float PassingAccuracy(MatchTeamStatistics statistics)
        {
            return statistics == null || statistics.PassesAttempted <= 0 ? 0f :
                (float)statistics.PassesCompleted * 100f / statistics.PassesAttempted;
        }

        private static void UpdateLiveMatchAnalysis(ITactiqonUiDataSource data,
            Label homeShots, Label awayShots, Label homePossession, Label awayPossession, Label momentum)
        {
            MatchTeamStatistics home = data.MatchHomeStatistics;
            MatchTeamStatistics away = data.MatchAwayStatistics;
            if (home == null || away == null) return;

            homeShots.text = data.MatchHomeName + ": " + home.Shots + " střel • " +
                home.ShotsOnTarget + " na branku";
            awayShots.text = data.MatchAwayName + ": " + away.Shots + " střel • " +
                away.ShotsOnTarget + " na branku";
            float homePassAccuracy = home.PassesAttempted <= 0 ? 0f :
                (float)home.PassesCompleted * 100f / home.PassesAttempted;
            float awayPassAccuracy = away.PassesAttempted <= 0 ? 0f :
                (float)away.PassesCompleted * 100f / away.PassesAttempted;
            homePossession.text = home.Possession + " % držení • " +
                homePassAccuracy.ToString("0.0") + " % přesnost přihrávek";
            awayPossession.text = away.Possession + " % držení • " +
                awayPassAccuracy.ToString("0.0") + " % přesnost přihrávek";

            MatchMomentumReport report = data.MatchMomentum;
            if (report == null)
            {
                momentum.text = "Momentum se zatím vyhodnocuje.";
                return;
            }

            string advantage = report.Advantage == "Home" ? data.MatchHomeName :
                report.Advantage == "Away" ? data.MatchAwayName : "Vyrovnaný průběh";
            momentum.text = "MOMENTUM  •  " + advantage + "  •  " +
                report.HomeMomentum + " : " + report.AwayMomentum;
        }

        private static void BuildTransfers(VisualElement page, Action<TactiqonScreen> navigate)
        {
            page.Add(TactiqonUiTheme.Heading("Přestupový trh", 25));
            page.Add(TactiqonUiTheme.MutedLabel("Vyhledávání hráčů, nabídky a smlouvy"));
            var card = Card(true);
            card.Add(TactiqonUiTheme.Heading("Přestupové okno", 18));
            card.Add(TactiqonUiTheme.MutedLabel("Letní okno • přehled trhu a sledovaných hráčů"));
            card.Add(TactiqonUiTheme.ActionButton("Prohlédnout soupisku", () => navigate(TactiqonScreen.Squad)));
            page.Add(card);
            BuildSimple(page, "Trh hráčů", "Vyhledávání podle pozice, věku a schopností", "Doporučení skautů", "Sledovaní hráči", "Historie přestupů");
        }

        private static void BuildSimple(VisualElement page, string title, string subtitle, string a, string b, string c)
        {
            page.Add(TactiqonUiTheme.Heading(title, 25));
            page.Add(TactiqonUiTheme.MutedLabel(subtitle));
            AddOption(page, a, "Otevřít přehled a podrobnosti");
            AddOption(page, b, "Správa a dostupné možnosti");
            AddOption(page, c, "Historie a další informace");
        }

        private static VisualElement Card(bool highlighted = false)
        {
            var card = new VisualElement();
            TactiqonUiTheme.StyleCard(card, highlighted);
            return card;
        }

        private static VisualElement Metric(string value, string caption)
        {
            var item = new VisualElement();
            item.style.flexGrow = 1;
            item.style.minWidth = 82;
            var number = TactiqonUiTheme.Heading(value, 17);
            number.style.color = TactiqonUiTheme.Orange;
            item.Add(number);
            item.Add(TactiqonUiTheme.MutedLabel(caption, 11));
            return item;
        }

        private static void AddShortcut(VisualElement parent, string title, Action action)
        {
            var button = TactiqonUiTheme.ActionButton(title, action);
            button.style.flexGrow = 1;
            button.style.minWidth = 110;
            parent.Add(button);
        }

        private static void AddOption(VisualElement parent, string title, string subtitle)
        {
            var card = Card();
            card.Add(TactiqonUiTheme.Heading(title, 16));
            card.Add(TactiqonUiTheme.MutedLabel(subtitle));
            parent.Add(card);
        }

        private static void AddPlayer(VisualElement parent, Player player, Action onClick)
        {
            var row = new Button(onClick);
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.justifyContent = Justify.SpaceBetween;
            row.style.backgroundColor = TactiqonUiTheme.Surface;
            row.style.borderBottomWidth = 1;
            row.style.borderBottomColor = TactiqonUiTheme.Border;
            row.style.paddingLeft = 4;
            row.style.paddingRight = 4;
            row.style.paddingTop = 9;
            row.style.paddingBottom = 9;
            var left = new VisualElement();
            left.Add(TactiqonUiTheme.Heading(player.FullName, 15));
            left.Add(TactiqonUiTheme.MutedLabel(PositionName(player.PrimaryPosition) + " • " + player.Age + " let"));
            row.Add(left);
            var right = new VisualElement();
            right.Add(TactiqonUiTheme.Heading(Overall(player).ToString() + " OVR", 15));
            right.Add(TactiqonUiTheme.MutedLabel("Kondice " + player.Condition.Fitness + " %"));
            row.Add(right);
            parent.Add(row);
        }

        private static int Overall(Player player)
        {
            return (player.Attributes.Pace + player.Attributes.Shooting + player.Attributes.Passing +
                player.Attributes.Technique + player.Attributes.Defending + player.Attributes.Physical +
                player.Attributes.Stamina) / 7;
        }

        private static string PositionName(string position)
        {
            switch (position)
            {
                case "Goalkeeper": return "Brankář";
                case "Centre Back": return "Stoper";
                case "Full Back": return "Krajní obránce";
                case "Defensive Midfielder": return "Defenzivní záložník";
                case "Central Midfielder": return "Střední záložník";
                case "Attacking Midfielder": return "Ofenzivní záložník";
                case "Winger": return "Křídelník";
                case "Striker": return "Útočník";
                default: return position;
            }
        }
    }
}