using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Tactiqon.Application.Seasons;
using Tactiqon.Domain.Players;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Transfers;
using Tactiqon.Simulation.Matches;

namespace Tactiqon.Presentation.UI
{
    internal enum TactiqonScreen
    {
        Home, Squad, PlayerDetail, Tactics, Matches, Transfers, Academy, Training, Scouting, Staff, Finances, Competitions, Statistics, Club, Press, Settings, Departments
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
                case TactiqonScreen.Squad: BuildTactics(page, data, navigate); break;
                case TactiqonScreen.PlayerDetail: BuildPlayerDetail(page, data, navigate); break;
                case TactiqonScreen.Tactics: BuildSquad(page, data, navigate); break;
                case TactiqonScreen.Matches: BuildMatches(page, data, navigate); break;
                case TactiqonScreen.Transfers: BuildTransfers(page, data, navigate); break;
                case TactiqonScreen.Academy: BuildAcademy(page, data, navigate); break;
                case TactiqonScreen.Training: BuildTraining(page, data, navigate); break;
                case TactiqonScreen.Scouting: BuildScouting(page, data, navigate); break;
                case TactiqonScreen.Staff: BuildStaff(page, data, navigate); break;
                case TactiqonScreen.Finances: BuildFinances(page, data); break;
                case TactiqonScreen.Competitions: BuildCompetitions(page, data); break;
                case TactiqonScreen.Statistics: BuildStatistics(page, data, navigate); break;
                case TactiqonScreen.Club: BuildClub(page, data, navigate); break;
                case TactiqonScreen.Press: BuildPress(page, data, navigate); break;
                case TactiqonScreen.Settings: BuildSettings(page); break;
                case TactiqonScreen.Departments: BuildDepartments(page, navigate); break;
            }
            return page;
        }

        private static void BuildHome(VisualElement page, ITactiqonUiDataSource data, Action<TactiqonScreen> navigate)
        {
            page.Add(TactiqonUiTheme.Heading("Klubový přehled", 25));
            page.Add(TactiqonUiTheme.MutedLabel(data.SeasonLabel + "  •  " + data.CompetitionName));
            page.Add(TactiqonUiTheme.MutedLabel("Přejeď do strany a projdi si hlavní klubové karty."));

            var dashboardCarousel = new ScrollView(ScrollViewMode.Horizontal);
            dashboardCarousel.style.width = Length.Percent(100);
            dashboardCarousel.style.height = 286;
            dashboardCarousel.style.marginBottom = 12;
            dashboardCarousel.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            dashboardCarousel.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            dashboardCarousel.contentContainer.style.flexDirection = FlexDirection.Row;
            dashboardCarousel.contentContainer.style.alignItems = Align.Stretch;

            var hero = Card();
            hero.style.width = Length.Percent(100);
            hero.style.flexShrink = 0;
            hero.style.marginRight = 12;
            hero.style.backgroundColor = TactiqonUiTheme.SurfaceRaised;

            // Compact club identity block: a restrained monogram crest keeps
            // the approved home layout recognizable before custom club crests exist.
            var clubIdentity = TactiqonUiTheme.Row();
            clubIdentity.style.alignItems = Align.Center;
            clubIdentity.style.marginBottom = 8;
            var crest = new VisualElement();
            crest.style.width = 58;
            crest.style.height = 58;
            crest.style.flexShrink = 0;
            crest.style.alignItems = Align.Center;
            crest.style.justifyContent = Justify.Center;
            crest.style.backgroundColor = TactiqonUiTheme.Surface;
            crest.style.borderTopWidth = 2;
            crest.style.borderBottomWidth = 2;
            crest.style.borderLeftWidth = 2;
            crest.style.borderRightWidth = 2;
            crest.style.borderTopColor = TactiqonUiTheme.Orange;
            crest.style.borderBottomColor = TactiqonUiTheme.Orange;
            crest.style.borderLeftColor = TactiqonUiTheme.Orange;
            crest.style.borderRightColor = TactiqonUiTheme.Orange;
            crest.style.borderTopLeftRadius = 14;
            crest.style.borderTopRightRadius = 14;
            crest.style.borderBottomLeftRadius = 14;
            crest.style.borderBottomRightRadius = 14;
            var monogram = new Label(ClubMonogram(data.ClubName));
            monogram.style.color = TactiqonUiTheme.Orange;
            monogram.style.fontSize = 21;
            monogram.style.unityFontStyleAndWeight = FontStyle.Bold;
            monogram.style.unityTextAlign = TextAnchor.MiddleCenter;
            crest.Add(monogram);
            clubIdentity.Add(crest);

            var clubDetails = new VisualElement();
            clubDetails.style.flexGrow = 1;
            clubDetails.style.minWidth = 0;
            clubDetails.style.marginLeft = 12;
            clubDetails.Add(TactiqonUiTheme.Heading(data.ClubName, 23));
            clubDetails.Add(TactiqonUiTheme.MutedLabel(data.SeasonLabel + " • " + data.CompetitionName));
            clubIdentity.Add(clubDetails);
            hero.Add(clubIdentity);
            hero.Add(TactiqonUiTheme.MutedLabel("SEZÓNNÍ CÍL  •  Umístit se mezi nejlepšími"));
            var stats = TactiqonUiTheme.Row();
            stats.Add(Metric(data.LeaguePosition > 0 ? data.LeaguePosition.ToString() + "." : "—", "Pozice v lize"));
            stats.Add(Metric(data.LeaguePoints.ToString(), "Bodů"));
            stats.Add(Metric((data.ClubBalance / 1000000m).ToString("0.00") + " mil. €", "Finance",
                data.ClubBalance >= 0 ? TactiqonUiTheme.Green : TactiqonUiTheme.Red));
            hero.Add(stats);
            dashboardCarousel.Add(hero);

            var match = Card(true);
            match.style.width = Length.Percent(100);
            match.style.flexShrink = 0;
            match.style.marginRight = 12;
            match.Add(TactiqonUiTheme.MutedLabel("DALŠÍ ZÁPAS"));
            match.Add(TactiqonUiTheme.Heading(data.ClubName + "  vs  " + data.NextOpponent, 18));
            match.Add(TactiqonUiTheme.MutedLabel(data.NextMatchLabel));
            match.Add(TactiqonUiTheme.ActionButton("Otevřít zápasový hub", () => navigate(TactiqonScreen.Matches), true));
            dashboardCarousel.Add(match);

            var shortcutsCard = Card();
            shortcutsCard.style.width = Length.Percent(100);
            shortcutsCard.style.flexShrink = 0;
            shortcutsCard.style.marginRight = 12;
            shortcutsCard.Add(TactiqonUiTheme.Heading("Rychlý přístup", 18));
            var shortcuts = TactiqonUiTheme.Row();
            AddShortcut(shortcuts, "Soupiska", () => navigate(TactiqonScreen.Tactics));
            AddShortcut(shortcuts, "Taktika", () => navigate(TactiqonScreen.Squad));
            AddShortcut(shortcuts, "Přestupy", () => navigate(TactiqonScreen.Transfers));
            AddShortcut(shortcuts, "Akademie", () => navigate(TactiqonScreen.Academy));
            AddShortcut(shortcuts, "Trénink", () => navigate(TactiqonScreen.Training));
            shortcutsCard.Add(shortcuts);
            dashboardCarousel.Add(shortcutsCard);

            // Match each swipe card to the actual mobile viewport instead of a
            // fixed design-resolution width. This keeps cards readable on narrow
            // phones and avoids clipped content on wider devices.
            dashboardCarousel.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                float cardWidth = Mathf.Max(300f, evt.newRect.width - 12f);
                hero.style.width = cardWidth;
                match.style.width = cardWidth;
                shortcutsCard.style.width = cardWidth;
            });
            page.Add(dashboardCarousel);

            var firstTeam = data.FirstTeamPlayers.Where(player => player != null && player.IsActive).ToList();
            int availablePlayers = firstTeam.Count(player => player.Condition.IsMatchFit);
            int injuredPlayers = firstTeam.Count(player => player.Condition.IsInjured ||
                player.Condition.IsInRehabilitation);
            int averageOverall = firstTeam.Count == 0 ? 0 :
                (int)Math.Round(firstTeam.Average(player => player.OverallRating));
            int averageFitness = firstTeam.Count == 0 ? 0 :
                (int)Math.Round(firstTeam.Average(player => player.Condition.Fitness));
            var readiness = Card(true);
            readiness.Add(TactiqonUiTheme.Heading("Připravenost A-týmu", 18));
            var readinessMetrics = TactiqonUiTheme.Row();
            readinessMetrics.style.flexWrap = Wrap.Wrap;
            readinessMetrics.Add(Metric(averageOverall.ToString(), "Průměrné OVR",
                PlayerCardTierColor(averageOverall)));
            readinessMetrics.Add(Metric(availablePlayers + " / " + firstTeam.Count,
                "Připravení hráči", availablePlayers >= 18 ? TactiqonUiTheme.Green :
                availablePlayers >= 11 ? TactiqonUiTheme.Yellow : TactiqonUiTheme.Red));
            readinessMetrics.Add(Metric(injuredPlayers.ToString(), "Zranění / rehabilitace",
                injuredPlayers > 0 ? TactiqonUiTheme.Red : TactiqonUiTheme.Green));
            readiness.Add(readinessMetrics);
            var fitnessBar = new ProgressBar();
            fitnessBar.lowValue = 0;
            fitnessBar.highValue = 100;
            fitnessBar.value = averageFitness;
            fitnessBar.title = "Průměrná kondice • " + averageFitness + " %";
            fitnessBar.style.height = 11;
            readiness.Add(fitnessBar);
            if (data is TactiqonCareerUiDataSource careerOverview)
            {
                var clubDynamics = TactiqonUiTheme.Row();
                clubDynamics.style.flexWrap = Wrap.Wrap;
                clubDynamics.Add(Metric(careerOverview.TeamMorale + " %", "Morálka týmu",
                    TactiqonUiTheme.ConditionColor(careerOverview.TeamMorale)));
                clubDynamics.Add(Metric(careerOverview.TeamChemistry + " %", "Týmová souhra",
                    TactiqonUiTheme.ConditionColor(careerOverview.TeamChemistry)));
                readiness.Add(clubDynamics);
            }
            string priority = injuredPlayers > 0
                ? "Priorita: zkontroluj zdravotní stav a rotaci sestavy."
                : availablePlayers < 11
                    ? "Pozor: nemáš dost připravených hráčů pro kompletní jedenáctku."
                    : data.ClubBalance < 0
                        ? "Priorita: stabilizuj finance klubu."
                        : "Tým je připraven. Zkontroluj taktiku a další zápas.";
            readiness.Add(TactiqonUiTheme.MutedLabel(priority));
            readiness.Add(TactiqonUiTheme.ActionButton("Otevřít tréninkové centrum",
                () => navigate(TactiqonScreen.Training), true));
            page.Add(readiness);

            var clubHealth = Card(true);
            clubHealth.Add(TactiqonUiTheme.Heading("Finance a postavení klubu", 18));
            var clubHealthMetrics = TactiqonUiTheme.Row();
            clubHealthMetrics.style.flexWrap = Wrap.Wrap;
            clubHealthMetrics.Add(Metric(data.ClubBalance.ToString("N0") + " €",
                "Zůstatek", data.ClubBalance < 0 ? TactiqonUiTheme.Red : TactiqonUiTheme.Green));
            clubHealthMetrics.Add(Metric(data.TransferBudget.ToString("N0") + " €",
                "Přestupový rozpočet", TactiqonUiTheme.Orange));
            clubHealthMetrics.Add(Metric(data.WeeklyWageBudget.ToString("N0") + " €",
                "Mzdový rozpočet / týden", TactiqonUiTheme.Blue));
            clubHealthMetrics.Add(Metric(data.ClubReputation.ToString(),
                "Reputace", TactiqonUiTheme.Yellow));
            clubHealth.Add(clubHealthMetrics);
            clubHealth.Add(TactiqonUiTheme.ActionButton("Otevřít finance",
                () => navigate(TactiqonScreen.Finances), true));
            page.Add(clubHealth);

            page.Add(TactiqonUiTheme.Heading("Všechna oddělení", 18));
            var departments = TactiqonUiTheme.Row();
            AddShortcut(departments, "Finance", () => navigate(TactiqonScreen.Finances));
            AddShortcut(departments, "Soutěže", () => navigate(TactiqonScreen.Competitions));
            AddShortcut(departments, "Statistiky", () => navigate(TactiqonScreen.Statistics));
            AddShortcut(departments, "Nastavení", () => navigate(TactiqonScreen.Settings));
            page.Add(departments);
            var notice = Card(true);
            notice.Add(TactiqonUiTheme.Heading("Manažerská schránka", 18));
            notice.Add(TactiqonUiTheme.MutedLabel(
                "Aktuální upozornění z kondice kádru a skutečných klubových financí."));
            int alertCount = 0;
            if (data.ClubBalance < 0)
            {
                alertCount++;
                notice.Add(TactiqonUiTheme.StatusChip("KRITICKÉ • ZÁPORNÝ ZŮSTATEK",
                    TactiqonUiTheme.Red));
                notice.Add(TactiqonUiTheme.MutedLabel(
                    "Klubový zůstatek: " + data.ClubBalance.ToString("N0") + " €."));
                notice.Add(TactiqonUiTheme.ActionButton("Řešit finance",
                    () => navigate(TactiqonScreen.Finances)));
            }
            if (injuredPlayers > 0)
            {
                alertCount++;
                notice.Add(TactiqonUiTheme.StatusChip("ZDRAVOTNÍ UPOZORNĚNÍ",
                    TactiqonUiTheme.Red));
                notice.Add(TactiqonUiTheme.MutedLabel(
                    injuredPlayers + " hráčů A-týmu je zraněných nebo v rehabilitaci."));
                notice.Add(TactiqonUiTheme.ActionButton("Otevřít zdravotní centrum",
                    () => navigate(TactiqonScreen.Training)));
            }
            if (availablePlayers < 11)
            {
                alertCount++;
                notice.Add(TactiqonUiTheme.StatusChip("NEDOSTATEČNĚ PŘIPRAVENÝ KÁDR",
                    TactiqonUiTheme.Yellow));
                notice.Add(TactiqonUiTheme.MutedLabel(
                    "Plně připravených hráčů: " + availablePlayers +
                    ". Před zápasem zkontroluj sestavu."));
                notice.Add(TactiqonUiTheme.ActionButton("Otevřít soupisku",
                    () => navigate(TactiqonScreen.Tactics)));
            }
            if (alertCount == 0)
            {
                notice.Add(TactiqonUiTheme.StatusChip("VŠE V POŘÁDKU",
                    TactiqonUiTheme.Green));
                notice.Add(TactiqonUiTheme.MutedLabel(
                    "Žádné kritické upozornění na finance ani připravenost A-týmu."));
            }

            List<FinancialTransaction> recentTransactions = data.RecentTransactions
                .OrderByDescending(transaction => transaction.Date).Take(3).ToList();
            notice.Add(TactiqonUiTheme.Heading("Poslední finanční pohyby", 14));
            if (recentTransactions.Count == 0)
            {
                notice.Add(TactiqonUiTheme.MutedLabel(
                    "Zatím nejsou zaznamenány žádné finanční transakce."));
            }
            else
            {
                foreach (FinancialTransaction transaction in recentTransactions)
                {
                    bool income = transaction.Type == FinancialTransactionType.TransferIncome ||
                        transaction.Type == FinancialTransactionType.Sponsorship ||
                        transaction.Type == FinancialTransactionType.PrizeMoney ||
                        transaction.Type == FinancialTransactionType.OtherIncome;
                    var transactionRow = TactiqonUiTheme.Row();
                    transactionRow.style.alignItems = Align.Center;
                    var details = new VisualElement();
                    details.style.flexGrow = 1;
                    details.style.minWidth = 0;
                    details.Add(TactiqonUiTheme.Heading(transaction.Description, 13));
                    details.Add(TactiqonUiTheme.MutedLabel(
                        transaction.Date.ToString("dd.MM.yyyy")));
                    transactionRow.Add(details);
                    transactionRow.Add(TactiqonUiTheme.StatusChip(
                        (income ? "+" : "−") + transaction.Amount.ToString("N0") + " €",
                        income ? TactiqonUiTheme.Green : TactiqonUiTheme.Red));
                    notice.Add(transactionRow);
                }
                notice.Add(TactiqonUiTheme.ActionButton("Otevřít finance",
                    () => navigate(TactiqonScreen.Finances)));
            }
            page.Add(notice);
        }

        private static string ClubMonogram(string clubName)
        {
            if (string.IsNullOrWhiteSpace(clubName)) return "FC";
            string[] words = clubName.Split(new[] { ' ', '-', '.' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length >= 2)
            {
                string first = words[words.Length - 2];
                string last = words[words.Length - 1];
                return char.ToUpperInvariant(first[0]).ToString() +
                    char.ToUpperInvariant(last[0]).ToString();
            }

            string compact = new string(clubName.Where(char.IsLetterOrDigit).Take(2).ToArray());
            return compact.Length == 0 ? "FC" : compact.ToUpperInvariant();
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

            var search = new TextField("Hledat hráče");
            TactiqonUiTheme.StyleInput(search);
            search.style.marginBottom = 8;
            search.style.width = Length.Percent(100);
            search.style.minHeight = 54;
            page.Add(search);

            var filterRow = TactiqonUiTheme.Row();
            var positionChoices = new System.Collections.Generic.List<string> { "Všechny pozice" };
            positionChoices.AddRange(data.FirstTeamPlayers.Select(player => PositionName(player.PrimaryPosition))
                .Distinct().OrderBy(position => position, StringComparer.Ordinal));
            var positionFilter = new DropdownField("Pozice", positionChoices, 0);
            TactiqonUiTheme.StyleInput(positionFilter);
            positionFilter.style.flexGrow = 1;
            positionFilter.style.minWidth = 0;
            positionFilter.style.flexBasis = 0;
            positionFilter.style.minHeight = 54;
            var sortChoices = new System.Collections.Generic.List<string>
                { "Celkové hodnocení", "Jméno", "Věk" };
            var sortFilter = new DropdownField("Seřadit", sortChoices, 0);
            TactiqonUiTheme.StyleInput(sortFilter);
            sortFilter.style.flexGrow = 1;
            sortFilter.style.minWidth = 0;
            sortFilter.style.flexBasis = 0;
            sortFilter.style.minHeight = 54;
            filterRow.Add(positionFilter);
            filterRow.Add(sortFilter);
            page.Add(filterRow);

            var resultCount = TactiqonUiTheme.MutedLabel(string.Empty);
            resultCount.style.marginBottom = 8;
            page.Add(resultCount);
            var card = Card();
            page.Add(card);

            Action refreshPlayers = () =>
            {
                string query = (search.value ?? string.Empty).Trim();
                string selectedPosition = positionFilter.value;
                var players = data.FirstTeamPlayers
                    .Where(player => string.IsNullOrEmpty(query) ||
                        player.FullName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    .Where(player => selectedPosition == "Všechny pozice" ||
                        PositionName(player.PrimaryPosition) == selectedPosition);

                switch (sortFilter.index)
                {
                    case 1:
                        players = players.OrderBy(player => player.FullName, StringComparer.OrdinalIgnoreCase);
                        break;
                    case 2:
                        players = players.OrderByDescending(player => player.Age)
                            .ThenBy(player => player.FullName, StringComparer.OrdinalIgnoreCase);
                        break;
                    default:
                        players = players.OrderByDescending(Overall)
                            .ThenBy(player => player.FullName, StringComparer.OrdinalIgnoreCase);
                        break;
                }

                var visiblePlayers = players.ToList();
                card.Clear();
                resultCount.text = "Zobrazeno " + visiblePlayers.Count + " z " +
                    data.FirstTeamPlayers.Count + " hráčů";
                if (visiblePlayers.Count == 0)
                {
                    card.Add(TactiqonUiTheme.MutedLabel("Žádný hráč neodpovídá zadanému hledání."));
                    return;
                }

                foreach (Player player in visiblePlayers)
                    AddPlayer(card, player, () =>
                    {
                        data.SelectPlayer(player.Id);
                        navigate(TactiqonScreen.PlayerDetail);
                    });
            };

            search.RegisterValueChangedCallback(_ => refreshPlayers());
            positionFilter.RegisterValueChangedCallback(_ => refreshPlayers());
            sortFilter.RegisterValueChangedCallback(_ => refreshPlayers());
            refreshPlayers();
            page.Add(TactiqonUiTheme.ActionButton("Otevřít taktiku a sestavu", () => navigate(TactiqonScreen.Squad), true));
        }

        private static void BuildPlayerDetail(VisualElement page, ITactiqonUiDataSource data, Action<TactiqonScreen> navigate)
        {
            Player player = data.SelectedPlayer;
            page.Add(TactiqonUiTheme.Heading("Profil hráče", 25));
            if (player == null)
            {
                page.Add(TactiqonUiTheme.MutedLabel("Vyber hráče ze soupisky."));
                page.Add(TactiqonUiTheme.ActionButton("Zpět na soupisku", () => navigate(TactiqonScreen.Tactics), true));
                return;
            }

            int overall = player.OverallRating;
            var hero = Card(true);
            var identity = TactiqonUiTheme.Row();
            identity.style.alignItems = Align.Center;
            identity.style.marginBottom = 8;
            Color portraitAccent = PlayerCardTierColor(overall);
            var portrait = new VisualElement();
            portrait.style.width = 76;
            portrait.style.height = 76;
            portrait.style.flexShrink = 0;
            portrait.style.alignItems = Align.Center;
            portrait.style.justifyContent = Justify.Center;
            portrait.style.backgroundColor = PlayerCardTierBackground(overall);
            portrait.style.borderTopWidth = 3;
            portrait.style.borderBottomWidth = 3;
            portrait.style.borderLeftWidth = 3;
            portrait.style.borderRightWidth = 3;
            portrait.style.borderTopColor = portraitAccent;
            portrait.style.borderBottomColor = portraitAccent;
            portrait.style.borderLeftColor = portraitAccent;
            portrait.style.borderRightColor = portraitAccent;
            portrait.style.borderTopLeftRadius = 38;
            portrait.style.borderTopRightRadius = 38;
            portrait.style.borderBottomLeftRadius = 38;
            portrait.style.borderBottomRightRadius = 38;
            var monogram = new Label(ClubMonogram(player.FullName));
            monogram.style.color = portraitAccent;
            monogram.style.fontSize = 25;
            monogram.style.unityFontStyleAndWeight = FontStyle.Bold;
            monogram.style.unityTextAlign = TextAnchor.MiddleCenter;
            portrait.Add(monogram);
            identity.Add(portrait);
            var identityDetails = new VisualElement();
            identityDetails.style.flexGrow = 1;
            identityDetails.style.minWidth = 0;
            identityDetails.style.marginLeft = 12;
            identityDetails.Add(TactiqonUiTheme.Heading(player.FullName, 21));
            identityDetails.Add(TactiqonUiTheme.MutedLabel(PositionName(player.PrimaryPosition) + " • " + player.Age +
                " let • " + (player.IsActive ? "Aktivní kariéra" : "Ukončená kariéra")));
            identityDetails.Add(TactiqonUiTheme.StatusChip("OVR " + overall, portraitAccent));
            identity.Add(identityDetails);
            hero.Add(identity);
            hero.Add(TactiqonUiTheme.MutedLabel("Herní styl: " + PlayingStyleName(player.PlayingStyle) +
                " • Osobnost: " + PersonalityName(player.PersonalityLabel)));
            hero.Add(TactiqonUiTheme.MutedLabel(
                "OVR zohledňuje technické atributy i mentální schopnosti podle hráčovy pozice."));
            var metrics = TactiqonUiTheme.Row();
            metrics.Add(Metric(overall.ToString(), "Celkové hodnocení", PlayerCardTierColor(overall)));
            metrics.Add(Metric(player.Condition.Fitness + " %", "Kondice", TactiqonUiTheme.ConditionColor(player.Condition.Fitness)));
            metrics.Add(Metric(player.Condition.Morale + " %", "Morálka", TactiqonUiTheme.ConditionColor(player.Condition.Morale)));
            metrics.Add(Metric(player.Condition.MatchSharpness + " %", "Rozehranost", TactiqonUiTheme.ConditionColor(player.Condition.MatchSharpness)));
            hero.Add(metrics);
            hero.Add(TactiqonUiTheme.MutedLabel("Odehráno " + player.Condition.MatchesPlayed +
                " zápasů • " + player.Condition.MinutesPlayed + " minut"));
            hero.Add(TactiqonUiTheme.StatusChip(
                player.Condition.IsInjured
                    ? "ZRANĚNÍ • " + player.Condition.InjuryDaysRemaining + " dní"
                    : player.Condition.IsInRehabilitation
                        ? "REHABILITACE • " + player.Condition.ReturnToPlayDaysRemaining + " dní"
                        : player.Condition.IsMatchFit ? "PŘIPRAVEN K ZÁPASU" : "NENÍ PLNĚ PŘIPRAVEN",
                player.Condition.IsInjured ? TactiqonUiTheme.Red :
                    player.Condition.IsInRehabilitation ? TactiqonUiTheme.Yellow :
                    player.Condition.IsMatchFit ? TactiqonUiTheme.Green : TactiqonUiTheme.Blue));
            page.Add(hero);

            var profileTabRow = TactiqonUiTheme.Row();
            profileTabRow.style.flexWrap = Wrap.Wrap;
            var profileTabHost = new VisualElement();
            var overviewTab = new VisualElement();
            var attributesTab = new VisualElement();
            var developmentTab = new VisualElement();
            var careerTab = new VisualElement();
            profileTabHost.Add(overviewTab);
            profileTabHost.Add(attributesTab);
            profileTabHost.Add(developmentTab);
            profileTabHost.Add(careerTab);

            // Recent form is based only on recorded competitive appearances.
            // Keep the five latest ratings visible regardless of the selected tab.
            var recentForm = Card(true);
            recentForm.Add(TactiqonUiTheme.Heading("Aktuální forma", 16));
            var recentRecords = player.CareerHistory.MatchRecords
                .Skip(Math.Max(0, player.CareerHistory.MatchRecords.Count - 5)).ToList();
            if (recentRecords.Count == 0)
            {
                recentForm.Add(TactiqonUiTheme.MutedLabel(
                    "Forma se zobrazí po prvních soutěžních minutách hráče."));
            }
            else
            {
                var formSummary = TactiqonUiTheme.Row();
                formSummary.style.alignItems = Align.Center;
                formSummary.style.flexWrap = Wrap.Wrap;
                formSummary.Add(Metric(player.RecentFormRating.ToString("0.00"),
                    "Průměrná forma", TactiqonUiTheme.RatingColor(
                        (int)Math.Round(player.RecentFormRating))));
                formSummary.Add(TactiqonUiTheme.MutedLabel(
                    "Posledních " + recentRecords.Count + " odehraných utkání"));
                recentForm.Add(formSummary);
                var ratingRow = TactiqonUiTheme.Row();
                ratingRow.style.flexWrap = Wrap.Wrap;
                foreach (PlayerCareerMatchRecord record in recentRecords)
                {
                    decimal rating = record.Contribution.Rating;
                    ratingRow.Add(TactiqonUiTheme.StatusChip(rating.ToString("0.0"),
                        TactiqonUiTheme.RatingColor((int)Math.Round(rating))));
                }
                recentForm.Add(ratingRow);
            }
            page.Add(recentForm);

            var profileTabButtons = new List<Button>();
            string[] profileTabNames = { "PŘEHLED", "ATRIBUTY", "ROZVOJ", "KARIÉRA" };
            VisualElement[] profileSections = { overviewTab, attributesTab, developmentTab, careerTab };
            Action<int> showProfileTab = selected =>
            {
                for (int i = 0; i < profileSections.Length; i++)
                    profileSections[i].style.display = i == selected
                        ? DisplayStyle.Flex : DisplayStyle.None;
                StyleTacticalChoiceButtons(profileTabButtons, selected);
            };
            for (int i = 0; i < profileTabNames.Length; i++)
            {
                int tabIndex = i;
                Button tabButton = CreateTacticalChoiceButton(profileTabNames[i],
                    () => showProfileTab(tabIndex));
                profileTabButtons.Add(tabButton);
                profileTabRow.Add(tabButton);
            }
            page.Add(profileTabRow);
            page.Add(profileTabHost);


            var attributes = Card();
            attributes.Add(TactiqonUiTheme.Heading("Hráčské atributy", 17));
            AddAttributeBar(attributes, "Rychlost", player.Attributes.Pace);
            AddAttributeBar(attributes, "Střelba", player.Attributes.Shooting);
            AddAttributeBar(attributes, "Přihrávky", player.Attributes.Passing);
            AddAttributeBar(attributes, "Technika", player.Attributes.Technique);
            AddAttributeBar(attributes, "Obrana", player.Attributes.Defending);
            AddAttributeBar(attributes, "Fyzická síla", player.Attributes.Physical);
            AddAttributeBar(attributes, "Výdrž", player.Attributes.Stamina);

            attributes.Add(TactiqonUiTheme.Heading("Podkategorie schopností", 16));
            attributes.Add(TactiqonUiTheme.MutedLabel("Hodnocení jednotlivých dovedností na stupnici 1–100. Hlavní kategorie představují jejich souhrn."));
            attributes.Add(TactiqonUiTheme.Heading("Rychlost", 14));
            AddAttributeBar(attributes, "Akcelerace", player.Attributes.Acceleration);
            AddAttributeBar(attributes, "Maximální rychlost", player.Attributes.SprintSpeed);
            AddAttributeBar(attributes, "Obratnost", player.Attributes.Agility);
            AddAttributeBar(attributes, "Rychlost reakcí", player.Attributes.ReactionSpeed);
            attributes.Add(TactiqonUiTheme.Heading("Střelba", 14));
            AddAttributeBar(attributes, "Zakončování", player.Attributes.Finishing);
            AddAttributeBar(attributes, "Střely z dálky", player.Attributes.LongShots);
            AddAttributeBar(attributes, "Hlavičkování", player.Attributes.Heading);
            AddAttributeBar(attributes, "Střely z voleje", player.Attributes.Volleys);
            AddAttributeBar(attributes, "Penalty", player.Attributes.Penalties);
            attributes.Add(TactiqonUiTheme.Heading("Přihrávky", 14));
            AddAttributeBar(attributes, "Krátké přihrávky", player.Attributes.ShortPassing);
            AddAttributeBar(attributes, "Dlouhé přihrávky", player.Attributes.LongPassing);
            AddAttributeBar(attributes, "Centry", player.Attributes.Crossing);
            AddAttributeBar(attributes, "Průnikové přihrávky", player.Attributes.ThroughBalls);
            attributes.Add(TactiqonUiTheme.Heading("Technika", 14));
            AddAttributeBar(attributes, "Driblink", player.Attributes.Dribbling);
            AddAttributeBar(attributes, "První dotek", player.Attributes.FirstTouch);
            AddAttributeBar(attributes, "Kontrola míče", player.Attributes.BallControl);
            AddAttributeBar(attributes, "Technické finesy", player.Attributes.SkillMoves);
            attributes.Add(TactiqonUiTheme.Heading("Obrana", 14));
            AddAttributeBar(attributes, "Odebírání míče", player.Attributes.Tackling);
            AddAttributeBar(attributes, "Bránění hráče", player.Attributes.Marking);
            AddAttributeBar(attributes, "Zachytávání přihrávek", player.Attributes.Interceptions);
            AddAttributeBar(attributes, "Obranné souboje", player.Attributes.DefensiveDuels);
            AddAttributeBar(attributes, "Blokování střel", player.Attributes.ShotBlocking);
            attributes.Add(TactiqonUiTheme.Heading("Fyzická síla", 14));
            AddAttributeBar(attributes, "Síla", player.Attributes.Strength);
            AddAttributeBar(attributes, "Výskok", player.Attributes.Jumping);
            AddAttributeBar(attributes, "Rovnováha", player.Attributes.Balance);
            AddAttributeBar(attributes, "Síla ve vzduchu", player.Attributes.AerialStrength);
            attributes.Add(TactiqonUiTheme.Heading("Výdrž", 14));
            AddAttributeBar(attributes, "Vytrvalost", player.Attributes.Endurance);
            AddAttributeBar(attributes, "Regenerace", player.Attributes.Recovery);
            AddAttributeBar(attributes, "Odolnost vůči únavě", player.Attributes.FatigueResistance);
            AddAttributeBar(attributes, "Pracovní kapacita", player.Attributes.WorkCapacity);
            attributesTab.Add(attributes);

            var mental = Card();
            mental.Add(TactiqonUiTheme.Heading("Mentální schopnosti a charakter", 17));
            mental.Add(TactiqonUiTheme.MutedLabel(
                "Vlastnosti ovlivňující rozhodování, čtení hry, spolupráci a dlouhodobý přístup k fotbalu."));
            AddAttributeBar(mental, "Rozhodování", player.MentalAttributes.Decisions);
            AddAttributeBar(mental, "Předvídavost", player.MentalAttributes.Anticipation);
            AddAttributeBar(mental, "Klid v zakončení a pod tlakem", player.MentalAttributes.Composure);
            AddAttributeBar(mental, "Koncentrace", player.MentalAttributes.Concentration);
            AddAttributeBar(mental, "Přehled", player.MentalAttributes.Vision);
            AddAttributeBar(mental, "Týmová spolupráce", player.MentalAttributes.Teamwork);
            AddAttributeBar(mental, "Pracovitost", player.MentalAttributes.WorkRate);
            AddAttributeBar(mental, "Vůdcovství", player.MentalAttributes.Leadership);
            AddAttributeBar(mental, "Odhodlání", player.MentalAttributes.Determination);
            AddAttributeBar(mental, "Disciplína", player.MentalAttributes.Discipline);
            AddAttributeBar(mental, "Profesionalita", player.MentalAttributes.Professionalism);
            AddAttributeBar(mental, "Ambice", player.MentalAttributes.Ambition);
            AddAttributeBar(mental, "Loajalita", player.MentalAttributes.Loyalty);
            AddAttributeBar(mental, "Temperament", player.MentalAttributes.Temperament);
            AddAttributeBar(mental, "Přizpůsobivost", player.MentalAttributes.Adaptability);
            attributesTab.Add(mental);

            var behavior = Card();
            behavior.Add(TactiqonUiTheme.Heading("Herní návyky", 17));
            behavior.Add(TactiqonUiTheme.MutedLabel(
                "Přirozené tendence hráče na hřišti. Nejde o pokyny trenéra pro konkrétní zápas."));
            AddAttributeBar(behavior, "Ochota riskovat", player.Behavior.RiskTaking);
            AddAttributeBar(behavior, "Kreativita a flair", player.Behavior.Flair);
            AddAttributeBar(behavior, "Pohyb bez míče", player.Behavior.OffBallMovement);
            AddAttributeBar(behavior, "Poziční disciplína", player.Behavior.PositionalDiscipline);
            AddAttributeBar(behavior, "Intenzita presinku", player.Behavior.PressingIntensity);
            AddAttributeBar(behavior, "Defenzivní agresivita", player.Behavior.DefensiveAggression);
            AddAttributeBar(behavior, "Ochota driblovat", player.Behavior.DribblingTendency);
            AddAttributeBar(behavior, "Střelba z dálky", player.Behavior.LongShotTendency);
            AddAttributeBar(behavior, "Náběhy za obranu", player.Behavior.RunsInBehind);
            AddAttributeBar(behavior, "Podržení míče", player.Behavior.HoldsUpPlay);
            attributesTab.Add(behavior);

            var development = Card();
            development.Add(TactiqonUiTheme.Heading("Potenciál a rozvoj", 17));
            development.Add(TactiqonUiTheme.MutedLabel("Odhadovaný OVR při dosažení současných odhadů atributů: " +
                player.PotentialOverallRating + " • nejde o pevnou garanci."));
            AddAttributeBar(development, "Potenciál rychlosti", player.DevelopmentProfile.PacePotential);
            AddAttributeBar(development, "Potenciál střelby", player.DevelopmentProfile.ShootingPotential);
            AddAttributeBar(development, "Potenciál přihrávek", player.DevelopmentProfile.PassingPotential);
            AddAttributeBar(development, "Potenciál techniky", player.DevelopmentProfile.TechniquePotential);
            AddAttributeBar(development, "Potenciál obrany", player.DevelopmentProfile.DefendingPotential);
            AddAttributeBar(development, "Potenciál fyzické síly", player.DevelopmentProfile.PhysicalPotential);
            AddAttributeBar(development, "Potenciál výdrže", player.DevelopmentProfile.StaminaPotential);
            development.Add(TactiqonUiTheme.MutedLabel("Tempo rozvoje " + player.DevelopmentProfile.DevelopmentRate +
                " / 135 • vrchol výkonnosti přibližně v " + player.DevelopmentProfile.PeakAge + " letech"));
            if (data.CanManagePlayerDevelopment(player.Id))
            {
                development.Add(TactiqonUiTheme.Heading("Individuální tréninkové zaměření", 15));
                development.Add(TactiqonUiTheme.MutedLabel(
                    "Zvol dlouhodobou prioritu. Vybraný atribut získá vyšší sezonní tréninkový bonus, ostatní se dál rozvíjejí běžným tempem. Změna se projeví při nejbližším uzavření sezony."));
                PlayerTrainingFocus[] focusValues = (PlayerTrainingFocus[])Enum.GetValues(typeof(PlayerTrainingFocus));
                string[] focusLabels = focusValues.Select(TrainingFocusName).ToArray();
                int selectedFocus = Array.IndexOf(focusValues, player.DevelopmentProfile.TrainingFocus);
                var focusField = new DropdownField("Zaměření", focusLabels.ToList(), Math.Max(0, selectedFocus));
                focusField.RegisterValueChangedCallback(change =>
                {
                    int index = Array.IndexOf(focusLabels, change.newValue);
                    if (index >= 0) data.SetPlayerTrainingFocus(player.Id, focusValues[index]);
                });
                development.Add(focusField);
            }
            developmentTab.Add(development);

            var developmentHistory = Card();
            developmentHistory.Add(TactiqonUiTheme.Heading("Historie vývoje hráče", 17));
            developmentHistory.Add(TactiqonUiTheme.MutedLabel(
                "Každý uzavřený ročník uchovává skutečný posun atributů, OVR a tehdy nastavené tréninkové zaměření."));
            if (player.DevelopmentHistory.Count == 0)
            {
                developmentHistory.Add(TactiqonUiTheme.MutedLabel(
                    "Zatím není uzavřena žádná sezona, ve které by byl zaznamenán roční rozvoj tohoto hráče."));
            }
            else
            {
                foreach (PlayerDevelopmentRecord record in player.DevelopmentHistory
                    .OrderByDescending(item => item.SeasonNumber))
                {
                    developmentHistory.Add(TactiqonUiTheme.Heading(
                        "Sezona " + record.SeasonNumber + " • věk " + record.PreviousAge + " → " +
                        record.NewAge + " • OVR " + record.PreviousOverallRating + " → " +
                        record.NewOverallRating, 14));
                    developmentHistory.Add(TactiqonUiTheme.MutedLabel(
                        "Zaměření: " + TrainingFocusName(record.TrainingFocus) + " • " +
                        DevelopmentAttributeChanges(record) + DevelopmentMentalChanges(record)));
                }
            }
            developmentTab.Add(developmentHistory);

            PlayerSeasonStatistics latestSeason = player.CareerHistory.Seasons
                .OrderByDescending(item => item.SeasonNumber).FirstOrDefault();
            var currentSeason = Card();
            currentSeason.Add(TactiqonUiTheme.Heading("Výkony v poslední evidované sezoně", 17));
            if (latestSeason == null || latestSeason.MatchesPlayed == 0)
            {
                currentSeason.Add(TactiqonUiTheme.MutedLabel(
                    "Statistiky sezony se zobrazí po prvním soutěžním startu."));
            }
            else
            {
                currentSeason.Add(TactiqonUiTheme.MutedLabel("Sezona " + latestSeason.SeasonNumber));
                var seasonMetrics = TactiqonUiTheme.Row();
                seasonMetrics.style.flexWrap = Wrap.Wrap;
                seasonMetrics.Add(Metric(latestSeason.MatchesPlayed.ToString(), "Zápasy"));
                seasonMetrics.Add(Metric(latestSeason.Goals.ToString(), "Góly"));
                seasonMetrics.Add(Metric(latestSeason.Assists.ToString(), "Asistence"));
                seasonMetrics.Add(Metric(latestSeason.AverageRating.ToString("0.00"),
                    "Průměrná známka", TactiqonUiTheme.RatingColor(
                        (int)Math.Round(latestSeason.AverageRating))));
                currentSeason.Add(seasonMetrics);
                currentSeason.Add(TactiqonUiTheme.MutedLabel(
                    latestSeason.MinutesPlayed + " minut • " + latestSeason.Shots +
                    " střel • " + latestSeason.KeyPasses + " klíčových přihrávek • " +
                    latestSeason.Tackles + " obranných zákroků"));
            }
            overviewTab.Add(currentSeason);

            var contract = Card();
            contract.Add(TactiqonUiTheme.Heading("Smlouva", 17));
            contract.Add(TactiqonUiTheme.MutedLabel("Od " + player.Contract.StartDate.ToString("dd.MM.yyyy") +
                " do " + player.Contract.EndDate.ToString("dd.MM.yyyy")));
            contract.Add(TactiqonUiTheme.MutedLabel("Mzda: " + player.Contract.WeeklyWage.ToString("N0") + " € / týden"));
            contract.Add(TactiqonUiTheme.MutedLabel("Odhadovaná hodnota: " +
                Tactiqon.Application.Transfers.TransferMarket.EstimateMarketValue(player).ToString("N0") + " €"));
            overviewTab.Add(contract);

            var history = Card();
            history.Add(TactiqonUiTheme.Heading("Kariérní statistiky", 17));
            history.Add(TactiqonUiTheme.MutedLabel("Zápasy " + player.CareerHistory.MatchesPlayed +
                " • Minuty " + player.CareerHistory.MinutesPlayed + " • Góly " + player.CareerHistory.Goals +
                " • Asistence " + player.CareerHistory.Assists));
            history.Add(TactiqonUiTheme.MutedLabel("Průměrná známka " + player.CareerHistory.AverageRating.ToString("0.00") +
                " • Žluté karty " + player.CareerHistory.YellowCards +
                " • Červené karty " + player.CareerHistory.RedCards));
            history.Add(TactiqonUiTheme.MutedLabel("Zákroky " + player.CareerHistory.Saves +
                " • Čistá konta " + player.CareerHistory.CleanSheets +
                " • Přestupy " + player.TransferCount));
            history.Add(TactiqonUiTheme.MutedLabel("Střely " + player.CareerHistory.Shots +
                " • Klíčové přihrávky " + player.CareerHistory.KeyPasses +
                " • Obranné zákroky " + player.CareerHistory.Tackles));
            careerTab.Add(history);

            var seasons = Card();
            seasons.Add(TactiqonUiTheme.Heading("Sezónní statistiky", 17));
            if (player.CareerHistory.Seasons.Count == 0)
            {
                seasons.Add(TactiqonUiTheme.MutedLabel("Hráč zatím nemá zaznamenané soutěžní starty."));
            }
            else
            {
                foreach (PlayerSeasonStatistics season in player.CareerHistory.Seasons
                    .OrderByDescending(item => item.SeasonNumber))
                {
                    seasons.Add(TactiqonUiTheme.Heading("Sezóna " + season.SeasonNumber, 14));
                    seasons.Add(TactiqonUiTheme.MutedLabel(
                        season.MatchesPlayed + " záp. • " + season.MinutesPlayed + " min. • " +
                        season.Goals + " G • " + season.Assists + " A • známka " +
                        season.AverageRating.ToString("0.00")));
                    seasons.Add(TactiqonUiTheme.MutedLabel(
                        "ŽK " + season.YellowCards + " • ČK " + season.RedCards +
                        " • zákroky " + season.Saves + " • čistá konta " + season.CleanSheets));
                    seasons.Add(TactiqonUiTheme.MutedLabel(
                        "Střely " + season.Shots + " • klíčové přihrávky " + season.KeyPasses +
                        " • obranné zákroky " + season.Tackles));
                }
            }
            careerTab.Add(seasons);

            var transfers = Card();
            transfers.Add(TactiqonUiTheme.Heading("Historie přestupů", 17));
            if (player.TransferHistory.Count == 0)
            {
                transfers.Add(TactiqonUiTheme.MutedLabel("V kariéře zatím není zaznamenán žádný trvalý přestup."));
            }
            else
            {
                foreach (PlayerTransferRecord transfer in player.TransferHistory.OrderByDescending(item => item.Date))
                {
                    string fromClub = string.IsNullOrWhiteSpace(transfer.FromClubId)
                        ? "Bez předchozího klubu" : data.GetClubName(transfer.FromClubId);
                    string toClub = string.IsNullOrWhiteSpace(transfer.ToClubId)
                        ? "Bez nového klubu" : data.GetClubName(transfer.ToClubId);
                    transfers.Add(TactiqonUiTheme.Heading(fromClub + " → " + toClub, 14));
                    transfers.Add(TactiqonUiTheme.MutedLabel(transfer.Date.ToString("dd.MM.yyyy") +
                        " • " + (transfer.Fee == 0 ? "Volný přestup" : transfer.Fee.ToString("N0") + " €") +
                        " • mzda " + transfer.WeeklyWage.ToString("N0") + " € / týden"));
                }
            }
            careerTab.Add(transfers);
            showProfileTab(0);
            page.Add(TactiqonUiTheme.ActionButton("Zpět na soupisku", () => navigate(TactiqonScreen.Tactics), true));
        }

        private static string TrainingFocusName(PlayerTrainingFocus focus)
        {
            switch (focus)
            {
                case PlayerTrainingFocus.Pace: return "Rychlost";
                case PlayerTrainingFocus.Shooting: return "Střelba";
                case PlayerTrainingFocus.Passing: return "Přihrávky";
                case PlayerTrainingFocus.Technique: return "Technika";
                case PlayerTrainingFocus.Defending: return "Obrana";
                case PlayerTrainingFocus.Physical: return "Fyzická síla";
                case PlayerTrainingFocus.Stamina: return "Výdrž";
                case PlayerTrainingFocus.Decisions: return "Rozhodování";
                case PlayerTrainingFocus.Anticipation: return "Předvídavost";
                case PlayerTrainingFocus.Composure: return "Klid v zakončení a pod tlakem";
                case PlayerTrainingFocus.Concentration: return "Koncentrace";
                case PlayerTrainingFocus.Vision: return "Přehled ve hře";
                case PlayerTrainingFocus.Teamwork: return "Týmová spolupráce";
                case PlayerTrainingFocus.WorkRate: return "Pracovitost";
                case PlayerTrainingFocus.Leadership: return "Vůdcovství";
                case PlayerTrainingFocus.Determination: return "Odhodlání";
                case PlayerTrainingFocus.Discipline: return "Disciplína";
                case PlayerTrainingFocus.Adaptability: return "Adaptabilita";
                case PlayerTrainingFocus.Acceleration: return "Akcelerace";
                case PlayerTrainingFocus.SprintSpeed: return "Maximální rychlost";
                case PlayerTrainingFocus.Agility: return "Obratnost";
                case PlayerTrainingFocus.ReactionSpeed: return "Rychlost reakcí";
                case PlayerTrainingFocus.Finishing: return "Zakončování";
                case PlayerTrainingFocus.LongShots: return "Střely z dálky";
                case PlayerTrainingFocus.Heading: return "Hlavičkování";
                case PlayerTrainingFocus.Volleys: return "Střely z voleje";
                case PlayerTrainingFocus.Penalties: return "Penalty";
                case PlayerTrainingFocus.ShortPassing: return "Krátké přihrávky";
                case PlayerTrainingFocus.LongPassing: return "Dlouhé přihrávky";
                case PlayerTrainingFocus.Crossing: return "Centry";
                case PlayerTrainingFocus.ThroughBalls: return "Průnikové přihrávky";
                case PlayerTrainingFocus.Dribbling: return "Driblink";
                case PlayerTrainingFocus.FirstTouch: return "První dotek";
                case PlayerTrainingFocus.BallControl: return "Kontrola míče";
                case PlayerTrainingFocus.SkillMoves: return "Technické finesy";
                case PlayerTrainingFocus.Tackling: return "Odebírání míče";
                case PlayerTrainingFocus.Marking: return "Bránění hráče";
                case PlayerTrainingFocus.Interceptions: return "Zachytávání přihrávek";
                case PlayerTrainingFocus.DefensiveDuels: return "Obranné souboje";
                case PlayerTrainingFocus.ShotBlocking: return "Blokování střel";
                case PlayerTrainingFocus.Strength: return "Síla";
                case PlayerTrainingFocus.Jumping: return "Výskok";
                case PlayerTrainingFocus.Balance: return "Rovnováha";
                case PlayerTrainingFocus.AerialStrength: return "Síla ve vzduchu";
                case PlayerTrainingFocus.Endurance: return "Vytrvalost";
                case PlayerTrainingFocus.Recovery: return "Regenerace";
                case PlayerTrainingFocus.FatigueResistance: return "Odolnost vůči únavě";
                case PlayerTrainingFocus.WorkCapacity: return "Pracovní kapacita";
                default: return "Vyvážený rozvoj";
            }
        }

        private static string DevelopmentAttributeChanges(PlayerDevelopmentRecord record)
        {
            var changes = new List<string>();
            AddDevelopmentChange(changes, "Rychlost", record.PreviousAttributes.Pace, record.NewAttributes.Pace);
            AddDevelopmentChange(changes, "Střelba", record.PreviousAttributes.Shooting, record.NewAttributes.Shooting);
            AddDevelopmentChange(changes, "Přihrávky", record.PreviousAttributes.Passing, record.NewAttributes.Passing);
            AddDevelopmentChange(changes, "Technika", record.PreviousAttributes.Technique, record.NewAttributes.Technique);
            AddDevelopmentChange(changes, "Obrana", record.PreviousAttributes.Defending, record.NewAttributes.Defending);
            AddDevelopmentChange(changes, "Síla", record.PreviousAttributes.Physical, record.NewAttributes.Physical);
            AddDevelopmentChange(changes, "Výdrž", record.PreviousAttributes.Stamina, record.NewAttributes.Stamina);
            AddDevelopmentChange(changes, "Akcelerace", record.PreviousAttributes.Acceleration, record.NewAttributes.Acceleration);
            AddDevelopmentChange(changes, "Max. rychlost", record.PreviousAttributes.SprintSpeed, record.NewAttributes.SprintSpeed);
            AddDevelopmentChange(changes, "Obratnost", record.PreviousAttributes.Agility, record.NewAttributes.Agility);
            AddDevelopmentChange(changes, "Reakce", record.PreviousAttributes.ReactionSpeed, record.NewAttributes.ReactionSpeed);
            AddDevelopmentChange(changes, "Zakončování", record.PreviousAttributes.Finishing, record.NewAttributes.Finishing);
            AddDevelopmentChange(changes, "Střely z dálky", record.PreviousAttributes.LongShots, record.NewAttributes.LongShots);
            AddDevelopmentChange(changes, "Hlavičkování", record.PreviousAttributes.Heading, record.NewAttributes.Heading);
            AddDevelopmentChange(changes, "Voleje", record.PreviousAttributes.Volleys, record.NewAttributes.Volleys);
            AddDevelopmentChange(changes, "Penalty", record.PreviousAttributes.Penalties, record.NewAttributes.Penalties);
            AddDevelopmentChange(changes, "Krátké přihrávky", record.PreviousAttributes.ShortPassing, record.NewAttributes.ShortPassing);
            AddDevelopmentChange(changes, "Dlouhé přihrávky", record.PreviousAttributes.LongPassing, record.NewAttributes.LongPassing);
            AddDevelopmentChange(changes, "Centry", record.PreviousAttributes.Crossing, record.NewAttributes.Crossing);
            AddDevelopmentChange(changes, "Průnikové přihrávky", record.PreviousAttributes.ThroughBalls, record.NewAttributes.ThroughBalls);
            AddDevelopmentChange(changes, "Driblink", record.PreviousAttributes.Dribbling, record.NewAttributes.Dribbling);
            AddDevelopmentChange(changes, "První dotek", record.PreviousAttributes.FirstTouch, record.NewAttributes.FirstTouch);
            AddDevelopmentChange(changes, "Kontrola míče", record.PreviousAttributes.BallControl, record.NewAttributes.BallControl);
            AddDevelopmentChange(changes, "Finesy", record.PreviousAttributes.SkillMoves, record.NewAttributes.SkillMoves);
            AddDevelopmentChange(changes, "Odebírání", record.PreviousAttributes.Tackling, record.NewAttributes.Tackling);
            AddDevelopmentChange(changes, "Bránění", record.PreviousAttributes.Marking, record.NewAttributes.Marking);
            AddDevelopmentChange(changes, "Intercepce", record.PreviousAttributes.Interceptions, record.NewAttributes.Interceptions);
            AddDevelopmentChange(changes, "Obranné souboje", record.PreviousAttributes.DefensiveDuels, record.NewAttributes.DefensiveDuels);
            AddDevelopmentChange(changes, "Blokování", record.PreviousAttributes.ShotBlocking, record.NewAttributes.ShotBlocking);
            AddDevelopmentChange(changes, "Síla", record.PreviousAttributes.Strength, record.NewAttributes.Strength);
            AddDevelopmentChange(changes, "Výskok", record.PreviousAttributes.Jumping, record.NewAttributes.Jumping);
            AddDevelopmentChange(changes, "Rovnováha", record.PreviousAttributes.Balance, record.NewAttributes.Balance);
            AddDevelopmentChange(changes, "Vzdušné souboje", record.PreviousAttributes.AerialStrength, record.NewAttributes.AerialStrength);
            AddDevelopmentChange(changes, "Vytrvalost", record.PreviousAttributes.Endurance, record.NewAttributes.Endurance);
            AddDevelopmentChange(changes, "Regenerace", record.PreviousAttributes.Recovery, record.NewAttributes.Recovery);
            AddDevelopmentChange(changes, "Odolnost únavě", record.PreviousAttributes.FatigueResistance, record.NewAttributes.FatigueResistance);
            AddDevelopmentChange(changes, "Pracovní kapacita", record.PreviousAttributes.WorkCapacity, record.NewAttributes.WorkCapacity);
            return changes.Count == 0 ? "Atributy beze změny" : string.Join(" • ", changes);
        }

        private static string DevelopmentMentalChanges(PlayerDevelopmentRecord record)
        {
            if (record.PreviousMentalAttributes == null || record.NewMentalAttributes == null)
                return string.Empty;
            var changes = new List<string>();
            AddDevelopmentChange(changes, "Rozhodování", record.PreviousMentalAttributes.Decisions, record.NewMentalAttributes.Decisions);
            AddDevelopmentChange(changes, "Předvídavost", record.PreviousMentalAttributes.Anticipation, record.NewMentalAttributes.Anticipation);
            AddDevelopmentChange(changes, "Klid", record.PreviousMentalAttributes.Composure, record.NewMentalAttributes.Composure);
            AddDevelopmentChange(changes, "Koncentrace", record.PreviousMentalAttributes.Concentration, record.NewMentalAttributes.Concentration);
            AddDevelopmentChange(changes, "Přehled", record.PreviousMentalAttributes.Vision, record.NewMentalAttributes.Vision);
            AddDevelopmentChange(changes, "Týmovost", record.PreviousMentalAttributes.Teamwork, record.NewMentalAttributes.Teamwork);
            AddDevelopmentChange(changes, "Pracovitost", record.PreviousMentalAttributes.WorkRate, record.NewMentalAttributes.WorkRate);
            AddDevelopmentChange(changes, "Vůdcovství", record.PreviousMentalAttributes.Leadership, record.NewMentalAttributes.Leadership);
            AddDevelopmentChange(changes, "Odhodlání", record.PreviousMentalAttributes.Determination, record.NewMentalAttributes.Determination);
            AddDevelopmentChange(changes, "Disciplína", record.PreviousMentalAttributes.Discipline, record.NewMentalAttributes.Discipline);
            AddDevelopmentChange(changes, "Adaptabilita", record.PreviousMentalAttributes.Adaptability, record.NewMentalAttributes.Adaptability);
            return changes.Count == 0 ? string.Empty : " • Mentální: " + string.Join(", ", changes);
        }

        private static void AddDevelopmentChange(List<string> changes, string label, int before, int after)
        {
            int difference = after - before;
            if (difference != 0)
                changes.Add(label + " " + (difference > 0 ? "+" : string.Empty) + difference);
        }

        private static void BuildFinances(VisualElement page, ITactiqonUiDataSource data)
        {
            page.Add(TactiqonUiTheme.Heading("Finance klubu", 25));
            page.Add(TactiqonUiTheme.MutedLabel("Aktuální stav financí a skutečně zaúčtované transakce"));
            var overview = Card(true);
            var balanceHeading = TactiqonUiTheme.Heading((data.ClubBalance / 1000000m).ToString("0.00") + " mil. €", 24);
            balanceHeading.style.color = data.ClubBalance >= 0 ? TactiqonUiTheme.Green : TactiqonUiTheme.Red;
            overview.Add(balanceHeading);
            overview.Add(TactiqonUiTheme.MutedLabel("Zůstatek na účtu"));
            overview.Add(TactiqonUiTheme.StatusChip(
                data.ClubBalance >= 0 ? "KLADNÝ ZŮSTATEK" : "ZÁPORNÝ ZŮSTATEK",
                data.ClubBalance >= 0 ? TactiqonUiTheme.Green : TactiqonUiTheme.Red));
            var metrics = TactiqonUiTheme.Row();
            metrics.Add(Metric((data.TransferBudget / 1000000m).ToString("0.00") + " mil.", "Přestupový rozpočet"));
            metrics.Add(Metric((data.WeeklyWageTotal / 1000m).ToString("0.0") + " tis.", "Týdenní mzdy"));
            overview.Add(metrics);
            overview.Add(TactiqonUiTheme.MutedLabel("Mzdový limit: " + data.WeeklyWageBudget.ToString("N0") + " € / týden"));
            if (data.WeeklyWageBudget > 0)
            {
                float wageUsage = (float)Math.Min(1d, Math.Max(0d,
                    (double)data.WeeklyWageTotal / data.WeeklyWageBudget));
                var wageBar = new ProgressBar();
                wageBar.lowValue = 0;
                wageBar.highValue = 100;
                wageBar.value = wageUsage * 100f;
                wageBar.title = "Využití mzdového rozpočtu • " + (wageUsage * 100f).ToString("0") + " %";
                wageBar.style.marginTop = 8;
                wageBar.style.marginBottom = 4;
                wageBar.style.height = 12;
                overview.Add(wageBar);
                if (wageUsage >= 1f)
                    overview.Add(TactiqonUiTheme.StatusChip("MZDOVÝ LIMIT PŘEKROČEN", TactiqonUiTheme.Red));
                else if (wageUsage >= 0.85f)
                    overview.Add(TactiqonUiTheme.StatusChip("BLÍŽÍŠ SE MZDOVÉMU LIMITU", TactiqonUiTheme.Yellow));
                else
                    overview.Add(TactiqonUiTheme.StatusChip("MZDY POD KONTROLOU", TactiqonUiTheme.Green));
            }
            page.Add(overview);

            if (data.OutstandingPayrollObligations.Count > 0)
            {
                var arrears = Card();
                long arrearsTotal = data.OutstandingPayrollObligations.Sum(item => item.Amount);
                arrears.Add(TactiqonUiTheme.Heading("Neuhrazené mzdy", 18));
                arrears.Add(TactiqonUiTheme.StatusChip(
                    data.OutstandingPayrollObligations.Count + " dlužných výplat • " +
                    (arrearsTotal / 1000m).ToString("N1") + " tis. €",
                    TactiqonUiTheme.Red));
                foreach (OutstandingPayrollObligation obligation in
                    data.OutstandingPayrollObligations.OrderBy(item => item.DueDate).Take(5))
                    arrears.Add(TactiqonUiTheme.MutedLabel(
                        obligation.DueDate.ToString("dd.MM.yyyy") + " • " +
                        obligation.Amount.ToString("N0") + " €"));
                arrears.Add(TactiqonUiTheme.MutedLabel(
                    "Systém přednostně splácí starší dlužné mzdy před novou týdenní výplatou."));
                page.Add(arrears);
            }

            ClubFinancialForecast forecast = data.FinancialForecast;
            if (forecast != null)
            {
                var forecastCard = Card();
                forecastCard.Add(TactiqonUiTheme.Heading("Měsíční finanční výhled", 18));
                forecastCard.Add(TactiqonUiTheme.MutedLabel(
                    "Konzervativní odhad pravidelných příjmů a výdajů. Nezapočítává přestupy, výhry ani návštěvnost."));
                var forecastMetrics = TactiqonUiTheme.Row();
                forecastMetrics.Add(Metric((forecast.MonthlySponsorIncome / 1000m).ToString("0.0") + " tis. €",
                    "Sponzoři / měsíc"));
                forecastMetrics.Add(Metric((forecast.MonthlyPayroll / 1000m).ToString("0.0") + " tis. €",
                    "Mzdy / měsíc"));
                forecastMetrics.Add(Metric((forecast.MonthlyStadiumCosts / 1000m).ToString("0.0") + " tis. €",
                    "Stadion / měsíc"));
                forecastCard.Add(forecastMetrics);
                var projectedNet = new Label("Odhadovaný měsíční výsledek: " +
                    (forecast.ProjectedMonthlyNet >= 0 ? "+" : "") +
                    (forecast.ProjectedMonthlyNet / 1000m).ToString("N1") + " tis. €");
                projectedNet.style.color = forecast.HasMonthlyDeficit
                    ? TactiqonUiTheme.Red : TactiqonUiTheme.Green;
                projectedNet.style.unityFontStyleAndWeight = FontStyle.Bold;
                projectedNet.style.marginTop = 6;
                forecastCard.Add(projectedNet);
                if (forecast.HasMonthlyDeficit)
                {
                    string runway = forecast.EstimatedRunwayMonths.HasValue
                        ? " • současná hotovost pokryje přibližně " +
                            forecast.EstimatedRunwayMonths.Value.ToString("0.0") + " měsíce"
                        : string.Empty;
                    forecastCard.Add(TactiqonUiTheme.StatusChip(
                        "POZOR: PRAVIDELNÉ NÁKLADY PŘEVYŠUJÍ PŘÍJMY" + runway,
                        TactiqonUiTheme.Red));
                }
                else
                {
                    forecastCard.Add(TactiqonUiTheme.StatusChip(
                        "PRAVIDELNÝ PROVOZ JE V PLUSU", TactiqonUiTheme.Green));
                }
                forecastCard.Add(TactiqonUiTheme.MutedLabel(
                    "Volný týdenní mzdový prostor: " +
                    forecast.RemainingWeeklyWageBudget.ToString("N0") + " €"));
                page.Add(forecastCard);
            }

            page.Add(TactiqonUiTheme.Heading("Poslední transakce", 18));
            if (data.RecentTransactions.Count == 0)
            {
                page.Add(TactiqonUiTheme.MutedLabel("Zatím nebyly zaúčtovány žádné transakce."));
                return;
            }

            long recentIncome = data.RecentTransactions
                .Where(transaction => IsIncome(transaction.Type)).Sum(transaction => transaction.Amount);
            long recentExpenses = data.RecentTransactions
                .Where(transaction => !IsIncome(transaction.Type)).Sum(transaction => transaction.Amount);
            var recentSummary = Card(true);
            recentSummary.Add(TactiqonUiTheme.Heading("Bilance posledních transakcí", 17));
            recentSummary.Add(TactiqonUiTheme.MutedLabel(
                "Součet nejvýše osmi posledních zaúčtovaných pohybů, nikoli celý účetní měsíc."));
            var recentMetrics = TactiqonUiTheme.Row();
            recentMetrics.style.flexWrap = Wrap.Wrap;
            recentMetrics.Add(Metric("+" + recentIncome.ToString("N0") + " €",
                "Příjmy", TactiqonUiTheme.Green));
            recentMetrics.Add(Metric("−" + recentExpenses.ToString("N0") + " €",
                "Výdaje", TactiqonUiTheme.Red));
            long recentNet = recentIncome - recentExpenses;
            recentMetrics.Add(Metric((recentNet >= 0 ? "+" : "−") +
                Math.Abs(recentNet).ToString("N0") + " €", "Čistá bilance",
                recentNet >= 0 ? TactiqonUiTheme.Green : TactiqonUiTheme.Red));
            recentSummary.Add(recentMetrics);
            page.Add(recentSummary);

            var transactions = Card();
            foreach (FinancialTransaction transaction in data.RecentTransactions)
            {
                var row = TactiqonUiTheme.Row();
                row.style.minHeight = 62;
                row.style.paddingTop = 7;
                row.style.paddingBottom = 7;
                row.style.borderBottomWidth = 1;
                row.style.borderBottomColor = TactiqonUiTheme.Border;
                var description = new VisualElement();
                description.style.flexGrow = 1;
                description.style.minWidth = 150;
                description.Add(TactiqonUiTheme.Heading(transaction.Description, 14));
                description.Add(TactiqonUiTheme.MutedLabel(transaction.Date.ToString("dd.MM.yyyy") + " • " + TransactionName(transaction.Type)));
                var amount = new Label(transaction.Amount.ToString("N0") + " €");
                amount.style.color = IsIncome(transaction.Type) ? TactiqonUiTheme.Green : TactiqonUiTheme.Orange;
                amount.style.fontSize = 15;
                amount.style.unityFontStyleAndWeight = FontStyle.Bold;
                amount.style.minWidth = 92;
                amount.style.unityTextAlign = TextAnchor.MiddleRight;
                row.Add(description);
                row.Add(amount);
                transactions.Add(row);
            }
            page.Add(transactions);
        }

        private static void BuildClub(VisualElement page, ITactiqonUiDataSource data, Action<TactiqonScreen> navigate)
        {
            page.Add(TactiqonUiTheme.Heading("Klub a komerce", 25));
            page.Add(TactiqonUiTheme.MutedLabel("Správa stadionu, návštěvnosti, fanoušků a obchodních partnerů."));

            var stadium = Card(true);
            stadium.Add(TactiqonUiTheme.Heading(data.StadiumName, 19));
            var stadiumMetrics = TactiqonUiTheme.Row();
            stadiumMetrics.Add(Metric(data.StadiumCapacity.ToString("N0"), "Kapacita míst"));
            stadiumMetrics.Add(Metric(data.StadiumCondition + " %", "Stav stadionu",
                TactiqonUiTheme.ConditionColor(data.StadiumCondition)));
            stadium.Add(stadiumMetrics);
            var stadiumCondition = new ProgressBar();
            stadiumCondition.lowValue = 0;
            stadiumCondition.highValue = 100;
            stadiumCondition.value = Mathf.Clamp(data.StadiumCondition, 0, 100);
            stadiumCondition.title = "Technický stav stadionu • " + data.StadiumCondition + " %";
            stadiumCondition.style.height = 12;
            stadiumCondition.style.marginTop = 5;
            stadiumCondition.style.marginBottom = 9;
            stadium.Add(stadiumCondition);
            stadium.Add(TactiqonUiTheme.MutedLabel("Měsíční provoz: " + data.StadiumCapacity.ToString("N0") +
                " € • údržba nyní: " + data.StadiumMaintenanceCost.ToString("N0") + " €"));
            stadium.Add(TactiqonUiTheme.Heading("Rozšíření stadionu", 15));
            var expansionActions = TactiqonUiTheme.Row();
            AddShortcut(expansionActions, "+1 000 míst • " + data.StadiumExpansionCost(1000).ToString("N0") + " €",
                () => { if (data.ExpandStadium(1000)) navigate(TactiqonScreen.Club); });
            AddShortcut(expansionActions, "+5 000 míst • " + data.StadiumExpansionCost(5000).ToString("N0") + " €",
                () => { if (data.ExpandStadium(5000)) navigate(TactiqonScreen.Club); });
            stadium.Add(expansionActions);
            var maintenance = TactiqonUiTheme.ActionButton("Provést údržbu • " +
                data.StadiumMaintenanceCost.ToString("N0") + " €", () =>
                {
                    if (data.MaintainStadium()) navigate(TactiqonScreen.Club);
                });
            maintenance.SetEnabled(data.StadiumCondition < 100 && data.ClubBalance >= data.StadiumMaintenanceCost);
            stadium.Add(maintenance);

            stadium.Add(TactiqonUiTheme.Heading("Ceny vstupenek", 15));
            var generalPrice = new IntegerField("Běžná") { value = data.StadiumGeneralTicketPrice };
            var premiumPrice = new IntegerField("Premium") { value = data.StadiumPremiumTicketPrice };
            var familyPrice = new IntegerField("Rodinná") { value = data.StadiumFamilyTicketPrice };
            foreach (IntegerField ticketField in new[] { generalPrice, premiumPrice, familyPrice })
            {
                ticketField.style.width = Length.Percent(100);
                ticketField.style.minHeight = 54;
                ticketField.style.marginBottom = 7;
            }
            stadium.Add(generalPrice);
            stadium.Add(premiumPrice);
            stadium.Add(familyPrice);
            stadium.Add(TactiqonUiTheme.ActionButton("Uložit ceny vstupenek", () =>
                {
                    if (data.SetTicketPrices(generalPrice.value, premiumPrice.value, familyPrice.value))
                        navigate(TactiqonScreen.Club);
                }, true));
            page.Add(stadium);

            var supporters = Card();
            supporters.Add(TactiqonUiTheme.Heading("Fanoušci a reputace", 17));
            var supporterMetrics = TactiqonUiTheme.Row();
            supporterMetrics.Add(Metric(data.SupporterBase.ToString("N0"), "Fanouškovská základna"));
            supporterMetrics.Add(Metric(data.SupporterMood + " %", "Nálada"));
            supporters.Add(supporterMetrics);
            var moodBar = new ProgressBar();
            moodBar.lowValue = 0;
            moodBar.highValue = 100;
            moodBar.value = Mathf.Clamp(data.SupporterMood, 0, 100);
            moodBar.title = "Nálada fanoušků • " + data.SupporterMood + " %";
            moodBar.style.height = 10;
            supporters.Add(moodBar);
            var loyaltyBar = new ProgressBar();
            loyaltyBar.lowValue = 0;
            loyaltyBar.highValue = 100;
            loyaltyBar.value = Mathf.Clamp(data.SupporterLoyalty, 0, 100);
            loyaltyBar.title = "Věrnost • " + data.SupporterLoyalty + " %";
            loyaltyBar.style.height = 10;
            supporters.Add(loyaltyBar);
            supporters.Add(TactiqonUiTheme.MutedLabel("Očekávání fanoušků " + data.SupporterExpectations + " %"));
            supporters.Add(TactiqonUiTheme.MutedLabel("Reputace klubu " + data.ClubReputation + " / 100"));
            var reputationBar = new ProgressBar();
            reputationBar.lowValue = 0;
            reputationBar.highValue = 100;
            reputationBar.value = Mathf.Clamp(data.ClubReputation, 0, 100);
            reputationBar.title = "Klubová reputace • " + data.ClubReputation + " / 100";
            reputationBar.style.height = 10;
            supporters.Add(reputationBar);
            page.Add(supporters);

            var sponsors = Card();
            sponsors.Add(TactiqonUiTheme.Heading("Sponzoři", 17));
            if (data.Sponsorships.Count == 0)
                sponsors.Add(TactiqonUiTheme.MutedLabel("Klub zatím nemá aktivní ani historické sponzorské smlouvy."));
            foreach (SponsorshipAgreement agreement in data.Sponsorships.OrderByDescending(item => item.EndDate).Take(8))
            {
                var row = TactiqonUiTheme.Row();
                var details = new VisualElement();
                details.style.flexGrow = 1;
                details.Add(TactiqonUiTheme.Heading(agreement.SponsorName, 14));
                details.Add(TactiqonUiTheme.MutedLabel(agreement.StartDate.ToString("dd.MM.yyyy") +
                    " – " + agreement.EndDate.ToString("dd.MM.yyyy") +
                    " • " + (data.IsSponsorshipActive(agreement.Id) ? "aktivní" : "ukončená")));
                row.Add(details);
                row.Add(new Label((agreement.AnnualValue / 1000m).ToString("0.#") + " tis. €/rok"));
                sponsors.Add(row);
            }
            page.Add(sponsors);

            var matchdays = Card();
            matchdays.Add(TactiqonUiTheme.Heading("Domácí zápasy a příjmy", 17));
            if (data.MatchdayReports.Count == 0)
                matchdays.Add(TactiqonUiTheme.MutedLabel("Příjmy ze vstupného se objeví po prvním domácím utkání."));
            foreach (MatchdayFinancialReport report in data.MatchdayReports.Take(6))
            {
                matchdays.Add(TactiqonUiTheme.MutedLabel(report.MatchId + " • " +
                    report.Attendance.ToString("N0") + " diváků • vstupné " +
                    report.TicketRevenue.ToString("N0") + " € • sponzoři " +
                    (report.SponsorBonus + report.MonthlySponsorIncome).ToString("N0") + " €"));
            }
            page.Add(matchdays);
        }

        private static void BuildStatistics(VisualElement page, ITactiqonUiDataSource data,
            Action<TactiqonScreen> navigate)
        {
            page.Add(TactiqonUiTheme.Heading("Statistiky", 25));
            page.Add(TactiqonUiTheme.MutedLabel(
                "Historické kariérní žebříčky napříč všemi kluby. Započítávají aktivní hráče, volné hráče i fotbalisty po konci kariéry."));

            if (data is TactiqonCareerUiDataSource careerStatistics)
            {
                var currentSeasonCard = Card(true);
                currentSeasonCard.Add(TactiqonUiTheme.Heading("Aktuální sezona • A-tým", 18));
                currentSeasonCard.Add(TactiqonUiTheme.MutedLabel(
                    "Výkony hráčů tvého klubu v právě probíhajícím ročníku."));
                var seasonEntries = data.FirstTeamPlayers.Select(player => new
                {
                    Player = player,
                    Statistics = player.CareerHistory.Seasons.FirstOrDefault(item =>
                        item.SeasonNumber == careerStatistics.SeasonNumber)
                }).Where(item => item.Player != null && item.Statistics != null).ToList();
                if (seasonEntries.Count == 0)
                {
                    currentSeasonCard.Add(TactiqonUiTheme.MutedLabel(
                        "Statistiky této sezony se zobrazí po prvních zaznamenaných výkonech."));
                }
                else
                {
                    currentSeasonCard.Add(TactiqonUiTheme.Heading("Střelci", 15));
                    foreach (var item in seasonEntries.OrderByDescending(item => item.Statistics.Goals)
                        .ThenBy(item => item.Player.FullName).Take(5))
                        currentSeasonCard.Add(TactiqonUiTheme.MutedLabel(
                            item.Player.FullName + " • " + item.Statistics.Goals + " gólů • " +
                            item.Statistics.MatchesPlayed + " zápasů"));
                    currentSeasonCard.Add(TactiqonUiTheme.Heading("Nahrávači", 15));
                    foreach (var item in seasonEntries.OrderByDescending(item => item.Statistics.Assists)
                        .ThenBy(item => item.Player.FullName).Take(5))
                        currentSeasonCard.Add(TactiqonUiTheme.MutedLabel(
                            item.Player.FullName + " • " + item.Statistics.Assists + " asistencí"));
                    currentSeasonCard.Add(TactiqonUiTheme.Heading("Průměrné hodnocení", 15));
                    foreach (var item in seasonEntries.Where(item => item.Statistics.MatchesPlayed >= 5)
                        .OrderByDescending(item => item.Statistics.AverageRating).Take(5))
                        currentSeasonCard.Add(TactiqonUiTheme.MutedLabel(
                            item.Player.FullName + " • " +
                            item.Statistics.AverageRating.ToString("0.00") + " • " +
                            item.Statistics.MatchesPlayed + " zápasů"));
                }
                page.Add(currentSeasonCard);
            }

            var attackingRankings = CreateStatisticsGroup("Útok a tvorba hry");
            AddCareerPlayerRanking(attackingRankings, "Nejlepší střelci", data.CareerTopScorers,
                entry => entry.Value.ToString("0") + " G  •  " +
                    entry.Player.CareerHistory.Assists + " A", data, navigate);
            AddCareerPlayerRanking(attackingRankings, "Nejlepší nahrávači", data.CareerTopAssists,
                entry => entry.Value.ToString("0") + " A  •  " +
                    entry.Player.CareerHistory.Goals + " G", data, navigate);
            AddCareerPlayerRanking(attackingRankings, "Nejvíce střel", data.CareerTopShots,
                entry => entry.Value.ToString("0") + " střel", data, navigate);
            AddCareerPlayerRanking(attackingRankings, "Klíčové přihrávky", data.CareerTopKeyPasses,
                entry => entry.Value.ToString("0") + " klíčových přihrávek", data, navigate);
            page.Add(attackingRankings);

            var goalkeeperRankings = CreateStatisticsGroup("Brankáři");
            AddCareerPlayerRanking(goalkeeperRankings, "Nejvíce zákroků", data.CareerTopGoalkeeperSaves,
                entry => entry.Value.ToString("0") + " zákroků", data, navigate);
            AddCareerPlayerRanking(goalkeeperRankings, "Nejvíce čistých kont", data.CareerTopCleanSheets,
                entry => entry.Value.ToString("0") + " čistých kont", data, navigate);
            page.Add(goalkeeperRankings);

            var performanceRankings = CreateStatisticsGroup("Výkonnost a vytížení");
            AddCareerPlayerRanking(performanceRankings, "Nejvíce odehraných zápasů", data.CareerTopAppearances,
                entry => entry.Value.ToString("0") + " záp.  •  " +
                    entry.Player.CareerHistory.MinutesPlayed + " min.", data, navigate);
            AddCareerPlayerRanking(performanceRankings, "Nejlepší průměrné hodnocení", data.CareerTopRatedPlayers,
                entry => entry.AverageRating.ToString("0.00") + " • " +
                    entry.Player.CareerHistory.MatchesPlayed + " záp.", data, navigate);
            page.Add(performanceRankings);

            var defensiveRankings = CreateStatisticsGroup("Obrana");
            AddCareerPlayerRanking(defensiveRankings, "Obranné zákroky", data.CareerTopTackles,
                entry => entry.Value.ToString("0") + " zákroků", data, navigate);
            page.Add(defensiveRankings);

            page.Add(TactiqonUiTheme.MutedLabel(
                "Průměrné hodnocení se zobrazuje až po minimálně deseti odehraných zápasech. Otevři hráče v žebříčku pro detail jeho celé kariéry."));
        }

        private static Foldout CreateStatisticsGroup(string title)
        {
            var group = new Foldout
            {
                text = title,
                value = false
            };
            group.style.marginBottom = 8;
            group.style.backgroundColor = TactiqonUiTheme.SurfaceRaised;
            group.style.borderTopLeftRadius = 12;
            group.style.borderTopRightRadius = 12;
            group.style.borderBottomLeftRadius = 12;
            group.style.borderBottomRightRadius = 12;
            group.style.paddingLeft = 8;
            group.style.paddingRight = 8;
            group.style.paddingTop = 6;
            group.style.paddingBottom = 6;
            return group;
        }

        private static void AddCareerPlayerRanking(VisualElement parent, string title,
            IReadOnlyList<PlayerCareerRankingEntry> rankings, Func<PlayerCareerRankingEntry, string> valueText,
            ITactiqonUiDataSource data, Action<TactiqonScreen> navigate)
        {
            var card = Card();
            card.Add(TactiqonUiTheme.Heading(title, 17));
            if (rankings.Count == 0)
            {
                card.Add(TactiqonUiTheme.MutedLabel("Zatím nejsou k dispozici žádné záznamy."));
            }
            else
            {
                int rank = 1;
                foreach (PlayerCareerRankingEntry entry in rankings)
                {
                    Player player = entry.Player;
                    var row = new Button(() =>
                    {
                        data.SelectPlayer(player.Id);
                        navigate(TactiqonScreen.PlayerDetail);
                    });
                    row.style.flexDirection = FlexDirection.Row;
                    row.style.alignItems = Align.Center;
                    row.style.justifyContent = Justify.SpaceBetween;
                    row.style.backgroundColor = TactiqonUiTheme.Surface;
                    row.style.borderBottomWidth = 1;
                    row.style.borderBottomColor = TactiqonUiTheme.Border;
                    row.style.paddingLeft = 4;
                    row.style.paddingRight = 4;
                    row.style.paddingTop = 8;
                    row.style.paddingBottom = 8;
                    var name = new Label(rank + ".  " + player.FullName);
                    name.style.flexGrow = 1;
                    name.style.color = TactiqonUiTheme.Text;
                    var value = new Label(valueText(entry));
                    value.style.color = TactiqonUiTheme.Orange;
                    row.Add(name);
                    row.Add(value);
                    card.Add(row);
                    rank++;
                }
            }
            parent.Add(card);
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
            var header = TactiqonUiTheme.Row();
            header.style.alignItems = Align.Center;
            header.style.paddingBottom = 7;
            header.style.borderBottomWidth = 1;
            header.style.borderBottomColor = TactiqonUiTheme.Border;
            var clubHeader = new Label("KLUB");
            clubHeader.style.flexGrow = 1;
            clubHeader.style.minWidth = 0;
            clubHeader.style.color = TactiqonUiTheme.Muted;
            clubHeader.style.fontSize = 10;
            clubHeader.style.unityFontStyleAndWeight = FontStyle.Bold;
            header.Add(clubHeader);
            AddLeagueTableHeader(header, "Z", 23);
            AddLeagueTableHeader(header, "V", 23);
            AddLeagueTableHeader(header, "R", 23);
            AddLeagueTableHeader(header, "P", 23);
            AddLeagueTableHeader(header, "+/-", 34);
            AddLeagueTableHeader(header, "B", 29, TactiqonUiTheme.Orange);
            table.Add(header);

            int position = 1;
            foreach (var entry in data.LeagueStandings)
            {
                bool managedClub = entry.ClubId == data.ClubId;
                var row = TactiqonUiTheme.Row();
                row.style.alignItems = Align.Center;
                row.style.minHeight = 43;
                row.style.paddingTop = 5;
                row.style.paddingBottom = 5;
                row.style.borderBottomWidth = 1;
                row.style.borderBottomColor = TactiqonUiTheme.Border;
                if (managedClub)
                {
                    row.style.backgroundColor = TactiqonUiTheme.SurfaceRaised;
                    row.style.borderLeftWidth = 3;
                    row.style.borderLeftColor = TactiqonUiTheme.Orange;
                    row.style.paddingLeft = 5;
                }

                var rank = new Label(position.ToString("00"));
                rank.style.width = 25;
                rank.style.flexShrink = 0;
                rank.style.color = managedClub ? TactiqonUiTheme.Orange : TactiqonUiTheme.Muted;
                rank.style.unityFontStyleAndWeight = FontStyle.Bold;
                rank.style.fontSize = 11;
                row.Add(rank);

                var name = new Label(data.GetClubName(entry.ClubId));
                name.style.flexGrow = 1;
                name.style.minWidth = 0;
                name.style.color = managedClub ? TactiqonUiTheme.Text : TactiqonUiTheme.Text;
                name.style.unityFontStyleAndWeight = managedClub ? FontStyle.Bold : FontStyle.Normal;
                name.style.fontSize = 11;
                name.style.whiteSpace = WhiteSpace.Normal;
                row.Add(name);

                AddLeagueTableValue(row, entry.Played.ToString(), 23);
                AddLeagueTableValue(row, entry.Won.ToString(), 23);
                AddLeagueTableValue(row, entry.Drawn.ToString(), 23);
                AddLeagueTableValue(row, entry.Lost.ToString(), 23);
                AddLeagueTableValue(row, (entry.GoalsFor - entry.GoalsAgainst).ToString("+0;-0;0"), 34);
                AddLeagueTableValue(row, entry.Points.ToString(), 29, TactiqonUiTheme.Orange, true);
                table.Add(row);
                position++;
            }

            if (position == 1)
                table.Add(TactiqonUiTheme.MutedLabel("Tabulka zatím nemá žádné týmy."));
            page.Add(table);
            page.Add(TactiqonUiTheme.MutedLabel(
                "Z = zápasy • V = výhry • R = remízy • P = prohry • +/- = rozdíl skóre • B = body."));

            if (data is TactiqonCareerUiDataSource leagueFormData)
            {
                var formCard = Card(true);
                formCard.Add(TactiqonUiTheme.Heading("Poslední ligové výsledky", 18));
                formCard.Add(TactiqonUiTheme.MutedLabel(
                    "Pět posledních skutečně odehraných zápasů tvého klubu."));
                if (leagueFormData.RecentLeagueResults.Count == 0)
                {
                    formCard.Add(TactiqonUiTheme.MutedLabel(
                        "Výsledky se zde objeví po odehrání prvního ligového utkání."));
                }
                else
                {
                    foreach (string result in leagueFormData.RecentLeagueResults)
                        formCard.Add(TactiqonUiTheme.MutedLabel(result));
                }
                page.Add(formCard);
            }

            if (data is TactiqonCareerUiDataSource careerData)
            {
                var cup = careerData.Competitions.DomesticCups.GetCup(careerData.ClubCountryId);
                var cupCard = Card(true);
                cupCard.Add(TactiqonUiTheme.Heading("Domácí pohár", 18));
                cupCard.Add(TactiqonUiTheme.MutedLabel(cup.IsComplete
                    ? "Soutěž je dokončena • vítěz: " + data.GetClubName(cup.WinnerClubId)
                    : "Aktuální fáze • " + cup.CurrentRound + ". kolo"));
                var managedCupFixture = cup.CurrentFixtures.FirstOrDefault(item =>
                    item.HomeClubId == data.ClubId || item.AwayClubId == data.ClubId);
                if (managedCupFixture != null)
                {
                    cupCard.Add(TactiqonUiTheme.Heading(
                        data.GetClubName(managedCupFixture.HomeClubId) + "  vs  " +
                        data.GetClubName(managedCupFixture.AwayClubId), 16));
                    cupCard.Add(TactiqonUiTheme.StatusChip("NEJBLIŽŠÍ POHÁROVÝ ZÁPAS",
                        TactiqonUiTheme.Orange));
                }
                else if (!cup.IsComplete && !cup.CompletedFixtures.Any(item =>
                    item.HomeClubId == data.ClubId || item.AwayClubId == data.ClubId))
                {
                    cupCard.Add(TactiqonUiTheme.MutedLabel("Klub zatím nemá v aktuálním pohárovém kole potvrzeného soupeře."));
                }
                var cupHistory = cup.CompletedFixtures
                    .Where(item => item.HomeClubId == data.ClubId || item.AwayClubId == data.ClubId)
                    .OrderByDescending(item => item.Round).Take(5).ToList();
                if (cupHistory.Count > 0)
                {
                    cupCard.Add(TactiqonUiTheme.MutedLabel("POSLEDNÍ POHÁROVÉ VÝSLEDKY"));
                    foreach (var fixture in cupHistory)
                    {
                        if (fixture.Result == null) continue;
                        cupCard.Add(TactiqonUiTheme.MutedLabel(
                            fixture.Round + ". kolo  •  " +
                            data.GetClubName(fixture.HomeClubId) + " " +
                            fixture.Result.HomeGoals + ":" + fixture.Result.AwayGoals + " " +
                            data.GetClubName(fixture.AwayClubId) +
                            (fixture.DecidedByPenalties ? " • penalty" : string.Empty)));
                    }
                }
                page.Add(cupCard);

                var champions = careerData.Competitions.ChampionsLeague;
                var championsCard = Card();
                championsCard.Add(TactiqonUiTheme.Heading("Liga mistrů", 18));
                bool qualified = champions.Participants.Contains(data.ClubId);
                if (!qualified)
                {
                    championsCard.Add(TactiqonUiTheme.MutedLabel(
                        "Klub se v této sezoně do Ligy mistrů nekvalifikoval."));
                }
                else
                {
                    var standing = champions.Standings.FirstOrDefault(item => item.ClubId == data.ClubId);
                    championsCard.Add(TactiqonUiTheme.StatusChip(
                        champions.IsComplete ? "SOUTĚŽ DOKONČENA" :
                        champions.IsLeaguePhaseComplete ? "VYŘAZOVACÍ FÁZE" : "LIGOVÁ FÁZE",
                        champions.IsComplete ? TactiqonUiTheme.Green : TactiqonUiTheme.Blue));
                    if (standing != null)
                    {
                        int rank = champions.Standings.ToList().FindIndex(item => item.ClubId == data.ClubId) + 1;
                        championsCard.Add(TactiqonUiTheme.Heading(
                            rank + ". místo • " + standing.Points + " bodů • " +
                            standing.Played + " odehraných zápasů", 16));
                    }
                    championsCard.Add(TactiqonUiTheme.MutedLabel(
                        "První čtyři týmy postupují přímo do osmifinále, další účastníci se určí v play-off."));
                    championsCard.Add(TactiqonUiTheme.Heading("Zápasy tvého klubu", 15));
                    bool anyFixture = false;
                    for (int i = 0; i < champions.LeagueFixtures.Count; i++)
                    {
                        var fixture = champions.LeagueFixtures[i];
                        if (fixture.HomeClubId != data.ClubId && fixture.AwayClubId != data.ClubId)
                            continue;
                        anyFixture = true;
                        string score = champions.LeagueResults.TryGetValue(i, out var result)
                            ? result.HomeGoals + ":" + result.AwayGoals : "—";
                        championsCard.Add(TactiqonUiTheme.MutedLabel(
                            "Kolo " + fixture.Round + " • " +
                            data.GetClubName(fixture.HomeClubId) + " " + score + " " +
                            data.GetClubName(fixture.AwayClubId)));
                    }
                    if (!anyFixture)
                        championsCard.Add(TactiqonUiTheme.MutedLabel("Rozpis zápasů zatím není k dispozici."));
                    if (champions.Playoff != null)
                    {
                        championsCard.Add(TactiqonUiTheme.Heading("Play-off", 15));
                        foreach (var fixture in champions.Playoff.CompletedFixtures.Where(item =>
                            item.HomeClubId == data.ClubId || item.AwayClubId == data.ClubId))
                        {
                            if (fixture.Result == null) continue;
                            championsCard.Add(TactiqonUiTheme.MutedLabel(
                                data.GetClubName(fixture.HomeClubId) + " " +
                                fixture.Result.HomeGoals + ":" + fixture.Result.AwayGoals + " " +
                                data.GetClubName(fixture.AwayClubId)));
                        }
                    }
                    if (champions.Knockout != null)
                    {
                        championsCard.Add(TactiqonUiTheme.Heading("Vyřazovací část", 15));
                        foreach (var fixture in champions.Knockout.CompletedFixtures.Where(item =>
                            item.HomeClubId == data.ClubId || item.AwayClubId == data.ClubId))
                        {
                            if (fixture.Result == null) continue;
                            championsCard.Add(TactiqonUiTheme.MutedLabel(
                                "Kolo " + fixture.Round + " • " +
                                data.GetClubName(fixture.HomeClubId) + " " +
                                fixture.Result.HomeGoals + ":" + fixture.Result.AwayGoals + " " +
                                data.GetClubName(fixture.AwayClubId)));
                        }
                    }
                }
                page.Add(championsCard);
            }
        }

        private static void AddLeagueTableHeader(VisualElement row, string text, float width,
            Color? color = null)
        {
            var label = new Label(text);
            label.style.width = width;
            label.style.flexShrink = 0;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.color = color ?? TactiqonUiTheme.Muted;
            label.style.fontSize = 10;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            row.Add(label);
        }

        private static void AddLeagueTableValue(VisualElement row, string text, float width,
            Color? color = null, bool bold = false)
        {
            var label = new Label(text);
            label.style.width = width;
            label.style.flexShrink = 0;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.color = color ?? TactiqonUiTheme.Text;
            label.style.fontSize = 11;
            if (bold) label.style.unityFontStyleAndWeight = FontStyle.Bold;
            row.Add(label);
        }

        private static void BuildTactics(VisualElement page, ITactiqonUiDataSource data,
            Action<TactiqonScreen> navigate)
        {
            var teamHeader = Card(true);
            var teamHeaderTop = TactiqonUiTheme.Row();
            teamHeaderTop.style.alignItems = Align.Center;
            teamHeaderTop.style.justifyContent = Justify.SpaceBetween;
            var teamIdentity = new VisualElement();
            teamIdentity.style.flexGrow = 1;
            teamIdentity.style.minWidth = 0;
            teamIdentity.Add(TactiqonUiTheme.MutedLabel("TACTIQON  /  PRVNÍ TÝM"));
            teamIdentity.Add(TactiqonUiTheme.Heading("Taktická sestava", 24));
            teamIdentity.Add(TactiqonUiTheme.MutedLabel(data.ClubName + " • vyber, přesuň a nastav hráče"));
            teamHeaderTop.Add(teamIdentity);
            var teamCountBadge = TactiqonUiTheme.StatusChip("11 NA HŘIŠTI", TactiqonUiTheme.Green);
            teamHeaderTop.Add(teamCountBadge);
            teamHeader.Add(teamHeaderTop);
            page.Add(teamHeader);

            IReadOnlyList<Player> squad = data.FirstTeamPlayers;
            if (squad == null || squad.Count == 0)
            {
                page.Add(TactiqonUiTheme.MutedLabel("Soupiska A-týmu zatím není dostupná."));
                page.Add(TactiqonUiTheme.ActionButton("Otevřít soupisku", () => navigate(TactiqonScreen.Tactics), true));
                return;
            }

            var depthCard = Card(true);
            depthCard.Add(TactiqonUiTheme.Heading("REPORT TÝMU • HLOUBKA KÁDRU", 16));
            var depthRow = TactiqonUiTheme.Row();
            depthRow.style.flexWrap = Wrap.Wrap;
            string[] depthGroups = { "Brankáři", "Obránci", "Záložníci", "Útočníci" };
            foreach (string group in depthGroups)
            {
                List<Player> groupPlayers = squad.Where(player => player != null && player.IsActive &&
                    SquadPositionGroup(player.PrimaryPosition) == group).ToList();
                int average = groupPlayers.Count == 0 ? 0 :
                    Mathf.RoundToInt((float)groupPlayers.Average(player => player.OverallRating));
                Color depthColor = groupPlayers.Count < 2 ? TactiqonUiTheme.Red :
                    groupPlayers.Count < 4 ? TactiqonUiTheme.Yellow : TactiqonUiTheme.Green;
                depthRow.Add(Metric(groupPlayers.Count + " hráčů",
                    group + " • průměr OVR " + average, depthColor));
            }
            depthCard.Add(depthRow);
            var dynamicsRow = TactiqonUiTheme.Row();
            dynamicsRow.Add(Metric(data.TeamMorale + " / 100", "Morálka",
                TactiqonUiTheme.ConditionColor(data.TeamMorale)));
            dynamicsRow.Add(Metric(data.TeamChemistry + " / 100", "Souhra",
                TactiqonUiTheme.ConditionColor(data.TeamChemistry)));
            depthCard.Add(dynamicsRow);

            List<Player> eligible = squad.Where(player => player != null && player.IsActive)
                .OrderByDescending(player => player.OverallRating)
                .ThenBy(player => player.FullName, StringComparer.OrdinalIgnoreCase).ToList();
            bool hasSavedLineup = data.StartingElevenPlayerIds.Count == 11 &&
                data.StartingElevenPlayerIds.All(id => eligible.Any(player => player.Id == id));
            var lineupIds = hasSavedLineup
                ? data.StartingElevenPlayerIds.ToList()
                : BuildSuggestedLineup(eligible);
            if (lineupIds.Count != 11)
            {
                page.Add(TactiqonUiTheme.MutedLabel("Pro sestavení jedenáctky je potřeba alespoň 11 hráčů."));
                page.Add(TactiqonUiTheme.ActionButton("Otevřít soupisku hráčů",
                    () => navigate(TactiqonScreen.Tactics), true));
                return;
            }
            if (!hasSavedLineup) data.SetStartingEleven(lineupIds);

            var formationChoices = new[] { "4-3-3", "4-2-3-1", "4-4-2", "3-5-2", "3-4-3", "5-4-1" };
            string selectedFormationName = formationChoices.Contains(data.TacticalFormationName)
                ? data.TacticalFormationName : "4-3-3";
            var pitchCard = Card(true);
            var pitchHeading = TactiqonUiTheme.Row();
            pitchHeading.style.alignItems = Align.Center;
            pitchHeading.style.justifyContent = Justify.SpaceBetween;
            var pitchTitle = new VisualElement();
            pitchTitle.style.flexGrow = 1;
            pitchTitle.Add(TactiqonUiTheme.Heading("HRACÍ PLOCHA", 16));
            pitchTitle.Add(TactiqonUiTheme.MutedLabel("Přetahuj karty a měň složení týmu"));
            pitchHeading.Add(pitchTitle);
            var liveFormationBadge = TactiqonUiTheme.StatusChip(selectedFormationName, TactiqonUiTheme.Orange);
            pitchHeading.Add(liveFormationBadge);
            pitchCard.Add(pitchHeading);
            var formationRow = new VisualElement();
            formationRow.style.flexDirection = FlexDirection.Row;
            formationRow.style.flexWrap = Wrap.Wrap;
            formationRow.style.marginBottom = 8;
            pitchCard.Add(formationRow);

            var pitch = new VisualElement();
            pitch.style.flexDirection = FlexDirection.Column;
            pitch.style.justifyContent = Justify.SpaceAround;
            pitch.style.alignItems = Align.Stretch;
            pitch.style.backgroundColor = new Color(0.055f, 0.235f, 0.17f, 1f);
            pitch.style.borderTopWidth = 2;
            pitch.style.borderBottomWidth = 2;
            pitch.style.borderLeftWidth = 2;
            pitch.style.borderRightWidth = 2;
            Color pitchBorder = new Color(0.36f, 0.59f, 0.45f, 1f);
            pitch.style.borderTopColor = pitchBorder;
            pitch.style.borderBottomColor = pitchBorder;
            pitch.style.borderLeftColor = pitchBorder;
            pitch.style.borderRightColor = pitchBorder;
            pitch.style.borderTopLeftRadius = 12;
            pitch.style.borderTopRightRadius = 12;
            pitch.style.borderBottomLeftRadius = 12;
            pitch.style.borderBottomRightRadius = 12;
            pitch.style.paddingLeft = 5;
            pitch.style.paddingRight = 5;
            pitch.style.paddingTop = 8;
            pitch.style.paddingBottom = 8;
            pitch.style.height = 470;
            pitch.style.minHeight = 470;
            pitch.style.position = Position.Relative;
            pitchCard.Add(pitch);

            var lineupSummary = TactiqonUiTheme.MutedLabel(string.Empty);
            lineupSummary.style.marginTop = 8;
            pitchCard.Add(lineupSummary);
            page.Add(pitchCard);
            page.Add(depthCard);

            string selectedPlayerId = lineupIds[0];
            var benchCard = Card();
            var benchHeading = TactiqonUiTheme.Row();
            benchHeading.style.alignItems = Align.Center;
            benchHeading.style.justifyContent = Justify.SpaceBetween;
            benchHeading.Add(TactiqonUiTheme.Heading("LAVIČKA", 16));
            benchHeading.Add(TactiqonUiTheme.StatusChip("DOTYKEM STŘÍDÁŠ", TactiqonUiTheme.Blue));
            benchCard.Add(benchHeading);
            benchCard.Add(TactiqonUiTheme.MutedLabel("Podrž kartu náhradníka a přetáhni ji na hráče v základní sestavě."));
            var benchContainer = new VisualElement();
            benchCard.Add(benchContainer);
            pitchCard.Add(benchCard);

            var instructionCard = Card(true);
            instructionCard.Add(TactiqonUiTheme.Heading("POKYNY VYBRANÉHO HRÁČE", 16));
            var selectedPlayerLabel = TactiqonUiTheme.MutedLabel(string.Empty);
            instructionCard.Add(selectedPlayerLabel);
            var roleNames = new[] { "Brankář", "Stoper", "Krajní obránce", "Defenzivní záložník",
                "Střední záložník", "Ofenzivní záložník", "Křídelník", "Útočník" };
            var roleValues = new[] { MatchPlayerRole.Goalkeeper, MatchPlayerRole.CentreBack,
                MatchPlayerRole.FullBack, MatchPlayerRole.DefensiveMidfielder,
                MatchPlayerRole.CentralMidfielder, MatchPlayerRole.AttackingMidfielder,
                MatchPlayerRole.Winger, MatchPlayerRole.Striker };
            var focusNames = new[] { "Vyváženě", "Útočit", "Bránit", "Držet pozici", "Volný pohyb", "Presovat" };
            var focusValues = new[] { MatchPlayerFocus.Balanced, MatchPlayerFocus.Attack,
                MatchPlayerFocus.Defend, MatchPlayerFocus.HoldPosition, MatchPlayerFocus.Roam,
                MatchPlayerFocus.Press };
            int selectedRoleIndex = 0;
            int selectedFocusIndex = 0;
            var roleChoiceButtons = new List<Button>();
            var focusChoiceButtons = new List<Button>();
            instructionCard.Add(TactiqonUiTheme.MutedLabel("HERNÍ ROLE"));
            var roleChoices = new VisualElement();
            roleChoices.style.flexDirection = FlexDirection.Row;
            roleChoices.style.flexWrap = Wrap.Wrap;
            roleChoices.style.marginBottom = 8;
            instructionCard.Add(roleChoices);
            for (int i = 0; i < roleNames.Length; i++)
            {
                int choice = i;
                var chip = CreateTacticalChoiceButton(roleNames[i], () =>
                {
                    selectedRoleIndex = choice;
                    StyleTacticalChoiceButtons(roleChoiceButtons, selectedRoleIndex);
                });
                roleChoiceButtons.Add(chip);
                roleChoices.Add(chip);
            }
            instructionCard.Add(TactiqonUiTheme.MutedLabel("CHOVÁNÍ NA HŘIŠTI"));
            var focusChoices = new VisualElement();
            focusChoices.style.flexDirection = FlexDirection.Row;
            focusChoices.style.flexWrap = Wrap.Wrap;
            focusChoices.style.marginBottom = 8;
            instructionCard.Add(focusChoices);
            for (int i = 0; i < focusNames.Length; i++)
            {
                int choice = i;
                var chip = CreateTacticalChoiceButton(focusNames[i], () =>
                {
                    selectedFocusIndex = choice;
                    StyleTacticalChoiceButtons(focusChoiceButtons, selectedFocusIndex);
                });
                focusChoiceButtons.Add(chip);
                focusChoices.Add(chip);
            }
            instructionCard.Add(TactiqonUiTheme.ActionButton("Uložit pokyny hráče", () =>
            {
                data.SetPlayerTacticalInstruction(selectedPlayerId,
                    roleValues[Math.Max(0, selectedRoleIndex)],
                    focusValues[Math.Max(0, selectedFocusIndex)]);
            }, true));
            pitchCard.Add(instructionCard);

            Action refreshPlayerInstruction = () =>
            {
                Player selectedPlayer = squad.FirstOrDefault(player => player.Id == selectedPlayerId);
                if (selectedPlayer == null) return;
                selectedPlayerLabel.text = selectedPlayer.FullName + " • " +
                    PositionName(selectedPlayer.PrimaryPosition) + " • OVR " + selectedPlayer.OverallRating;
                ClubPlayerTacticalInstruction instruction = data.GetPlayerTacticalInstruction(selectedPlayerId);
                MatchPlayerRole role = DefaultTacticalRole(selectedPlayer.PrimaryPosition);
                MatchPlayerFocus focus = MatchPlayerFocus.Balanced;
                if (instruction != null)
                {
                    if (Enum.TryParse(instruction.Role, out MatchPlayerRole savedRole)) role = savedRole;
                    if (Enum.TryParse(instruction.Focus, out MatchPlayerFocus savedFocus)) focus = savedFocus;
                }
                int roleIndex = Array.IndexOf(roleValues, role);
                int focusIndex = Array.IndexOf(focusValues, focus);
                selectedRoleIndex = roleIndex < 0 ? 0 : roleIndex;
                selectedFocusIndex = focusIndex < 0 ? 0 : focusIndex;
                StyleTacticalChoiceButtons(roleChoiceButtons, selectedRoleIndex);
                StyleTacticalChoiceButtons(focusChoiceButtons, selectedFocusIndex);
            };

            Action renderPitch = null;
            renderPitch = () =>
            {
                pitch.Clear();
                AddPitchMarkings(pitch);
                benchContainer.Clear();
                MatchFormation selectedFormation = FormationFromName(selectedFormationName);
                List<Player> selectedPlayers = lineupIds.Select(id =>
                    eligible.FirstOrDefault(player => player.Id == id))
                    .Where(player => player != null).ToList();

                // The user controls the team attacking upward. The goalkeeper is always
                // anchored at the bottom, just as on a conventional portrait tactics board.
                Player goalkeeper = selectedPlayers.FirstOrDefault(player =>
                    !string.IsNullOrEmpty(player.PrimaryPosition) &&
                    (player.PrimaryPosition.IndexOf("Goalkeeper", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     string.Equals(player.PrimaryPosition, "GK", StringComparison.OrdinalIgnoreCase)))
                    ?? selectedPlayers.FirstOrDefault();
                List<Player> goalkeepers = goalkeeper == null
                    ? new List<Player>() : new List<Player> { goalkeeper };
                List<Player> outfieldPlayers = goalkeeper == null ? selectedPlayers :
                    selectedPlayers.Where(player => player.Id != goalkeeper.Id).ToList();
                List<Player> defenders = outfieldPlayers.Take(selectedFormation.Defenders).ToList();
                List<Player> midfielders = outfieldPlayers.Skip(selectedFormation.Defenders)
                    .Take(selectedFormation.Midfielders).ToList();
                List<Player> forwards = outfieldPlayers.Skip(selectedFormation.Defenders +
                    selectedFormation.Midfielders).Take(selectedFormation.Forwards).ToList();

                var attackDirection = new Label("ÚTOČNÝ SMĚR  ↑");
                attackDirection.style.color = new Color(0.82f, 0.93f, 0.84f, 0.9f);
                attackDirection.style.fontSize = 9;
                attackDirection.style.unityFontStyleAndWeight = FontStyle.Bold;
                attackDirection.style.unityTextAlign = TextAnchor.MiddleCenter;
                pitch.Add(attackDirection);

                Action<string> selectOnPitch = id =>
                {
                    selectedPlayerId = id;
                    refreshPlayerInstruction();
                    renderPitch();
                };
                Action<string, string> moveOnPitch = (movingId, targetId) =>
                {
                    int movingIndex = lineupIds.IndexOf(movingId);
                    int targetIndex = lineupIds.IndexOf(targetId);
                    if (movingIndex < 0 && targetIndex < 0) return;
                    List<string> proposed = lineupIds.ToList();
                    if (movingIndex >= 0 && targetIndex >= 0)
                    {
                        string displaced = proposed[targetIndex];
                        proposed[targetIndex] = movingId;
                        proposed[movingIndex] = displaced;
                    }
                    else if (movingIndex >= 0)
                        proposed[movingIndex] = targetId;
                    else
                        proposed[targetIndex] = movingId;

                    if (data.SetStartingEleven(proposed))
                    {
                        lineupIds.Clear();
                        lineupIds.AddRange(proposed);
                        selectedPlayerId = movingId;
                        refreshPlayerInstruction();
                        renderPitch();
                    }
                };

                AddTacticsPitchLine(pitch, forwards, data, "ÚTOK",
                    selectedPlayerId, selectOnPitch, moveOnPitch);
                AddTacticsPitchLine(pitch, midfielders, data, "ZÁLOHA",
                    selectedPlayerId, selectOnPitch, moveOnPitch);
                AddTacticsPitchLine(pitch, defenders, data, "OBRANA",
                    selectedPlayerId, selectOnPitch, moveOnPitch);
                AddTacticsPitchLine(pitch, goalkeepers, data, "BRANKÁŘ",
                    selectedPlayerId, selectOnPitch, moveOnPitch);

                var ownGoal = new Label("VLASTNÍ BRANKA  ↓");
                ownGoal.style.color = new Color(0.82f, 0.93f, 0.84f, 0.9f);
                ownGoal.style.fontSize = 9;
                ownGoal.style.unityFontStyleAndWeight = FontStyle.Bold;
                ownGoal.style.unityTextAlign = TextAnchor.MiddleCenter;
                pitch.Add(ownGoal);

                List<Player> benchPlayers = eligible.Where(player => !lineupIds.Contains(player.Id))
                    .Take(9).ToList();
                var benchRow = new VisualElement();
                benchRow.style.flexDirection = FlexDirection.Row;
                benchRow.style.flexWrap = Wrap.Wrap;
                benchRow.style.justifyContent = Justify.Center;
                foreach (Player reserve in benchPlayers)
                {
                    var reserveCard = CreateTacticalPlayerCard(reserve, data, false, true,
                        () => { selectedPlayerId = reserve.Id; refreshPlayerInstruction(); },
                        moveOnPitch);
                    reserveCard.style.flexGrow = 1;
                    reserveCard.style.flexShrink = 1;
                    reserveCard.style.minWidth = 100;
                    reserveCard.style.maxWidth = 210;
                    reserveCard.style.minHeight = 70;
                    reserveCard.style.marginRight = 3;
                    reserveCard.style.marginBottom = 5;
                    benchRow.Add(reserveCard);
                }
                benchContainer.Add(benchRow);

                int unavailable = selectedPlayers.Count(player => !player.Condition.IsMatchFit);
                lineupSummary.text = selectedFormation.Name + "  •  " + selectedPlayers.Count +
                    "/11 v základu" + (unavailable > 0 ? "  •  " + unavailable + " nedostupných" : "");
                lineupSummary.style.color = unavailable > 0 ? TactiqonUiTheme.Red : TactiqonUiTheme.Muted;
            };

            Action renderFormationButtons = null;
            renderFormationButtons = () =>
            {
                formationRow.Clear();
                foreach (string name in formationChoices)
                {
                    bool active = name == selectedFormationName;
                    var button = new Button(() =>
                    {
                        selectedFormationName = name;
                        data.SetTacticalFormation(name);
                        liveFormationBadge.text = name;
                        renderFormationButtons();
                        renderPitch();
                    }) { text = name };
                    button.style.minHeight = 44;
                    button.style.minWidth = 88;
                    button.style.flexGrow = 1;
                    button.style.marginRight = 5;
                    button.style.marginBottom = 5;
                    button.style.borderTopLeftRadius = 11;
                    button.style.borderTopRightRadius = 11;
                    button.style.borderBottomLeftRadius = 11;
                    button.style.borderBottomRightRadius = 11;
                    button.style.borderTopWidth = active ? 2 : 1;
                    button.style.borderBottomWidth = active ? 2 : 1;
                    button.style.borderLeftWidth = active ? 2 : 1;
                    button.style.borderRightWidth = active ? 2 : 1;
                    button.style.borderTopColor = active ? TactiqonUiTheme.Orange : TactiqonUiTheme.Border;
                    button.style.borderBottomColor = active ? TactiqonUiTheme.Orange : TactiqonUiTheme.Border;
                    button.style.borderLeftColor = active ? TactiqonUiTheme.Orange : TactiqonUiTheme.Border;
                    button.style.borderRightColor = active ? TactiqonUiTheme.Orange : TactiqonUiTheme.Border;
                    button.style.backgroundColor = active ? TactiqonUiTheme.Orange : TactiqonUiTheme.SurfaceRaised;
                    button.style.color = active ? Color.white : TactiqonUiTheme.Text;
                    button.style.unityFontStyleAndWeight = FontStyle.Bold;
                    formationRow.Add(button);
                }
            };

            // Team instructions live directly below the pitch, not on a detached page.
            var teamTactics = Card();
            teamTactics.Add(TactiqonUiTheme.Heading("TÝMOVÁ TAKTIKA", 17));
            teamTactics.Add(TactiqonUiTheme.MutedLabel(
                "Pět herních plánů pro rychlou změnu stylu a přesné doladění jednotlivých parametrů."));
            int pressing = data.TacticalPressing;
            int tempo = data.TacticalTempo;
            int width = data.TacticalWidth;
            int defensiveLine = data.TacticalDefensiveLine;
            int mentality = data.TacticalMentality;
            var teamTacticsSummary = TactiqonUiTheme.MutedLabel(
                DescribeTeamTactics(pressing, tempo, width, defensiveLine, mentality));
            teamTactics.Add(teamTacticsSummary);
            AddTacticalPlanButtons(teamTactics, tactics =>
            {
                data.SetTeamTactics(tactics);
                navigate(TactiqonScreen.Squad);
            });
            Action applyTeamTactics = () =>
            {
                data.SetTeamTactics(new MatchTactics(
                    pressing, tempo, width, defensiveLine, mentality));
                teamTacticsSummary.text = DescribeTeamTactics(
                    pressing, tempo, width, defensiveLine, mentality);
            };
            teamTactics.Add(CreateTacticalStepControl("Presink", pressing, value =>
            {
                pressing = value;
                applyTeamTactics();
            }));
            teamTactics.Add(CreateTacticalStepControl("Tempo", tempo, value =>
            {
                tempo = value;
                applyTeamTactics();
            }));
            teamTactics.Add(CreateTacticalStepControl("Šířka", width, value =>
            {
                width = value;
                applyTeamTactics();
            }));
            teamTactics.Add(CreateTacticalStepControl("Výška obrany", defensiveLine, value =>
            {
                defensiveLine = value;
                applyTeamTactics();
            }));
            teamTactics.Add(CreateTacticalStepControl("Mentalita", mentality, value =>
            {
                mentality = value;
                applyTeamTactics();
            }));
            pitchCard.Add(teamTactics);

            page.Add(TactiqonUiTheme.ActionButton("Kompletní soupiska hráčů",
                () => navigate(TactiqonScreen.Tactics), false));
            page.Add(TactiqonUiTheme.ActionButton("Zápasy a živý přenos",
                () => navigate(TactiqonScreen.Matches), false));

            renderFormationButtons();
            refreshPlayerInstruction();
            renderPitch();
        }

        private static void AddTacticalPlanButtons(VisualElement container,
            Action<MatchTactics> apply)
        {
            container.Add(TactiqonUiTheme.MutedLabel("RYCHLÉ HERNÍ PLÁNY"));
            var plans = TactiqonUiTheme.Row();
            plans.style.flexWrap = Wrap.Wrap;
            plans.Add(CreateTacticalChoiceButton("ULTRA DEF", () =>
                apply(new MatchTactics(28, 34, 38, 28, 18))));
            plans.Add(CreateTacticalChoiceButton("DEFENZIVA", () =>
                apply(new MatchTactics(42, 44, 44, 40, 35))));
            plans.Add(CreateTacticalChoiceButton("VYVÁŽENÁ", () =>
                apply(new MatchTactics(50, 50, 50, 50, 50))));
            plans.Add(CreateTacticalChoiceButton("ÚTOČNÁ", () =>
                apply(new MatchTactics(65, 66, 62, 61, 70))));
            plans.Add(CreateTacticalChoiceButton("ULTRA ÚTOK", () =>
                apply(new MatchTactics(82, 82, 78, 76, 90))));
            container.Add(plans);
        }

        private static string DescribeTeamTactics(int pressing, int tempo,
            int width, int defensiveLine, int mentality)
        {
            var effects = new List<string>();
            if (pressing >= 70) effects.Add("vysoký presink zvyšuje šanci získat míč, ale rychleji unaví hráče");
            else if (pressing <= 35) effects.Add("nižší presink šetří síly a drží tým kompaktněji");
            else effects.Add("vyvážený presink kombinuje aktivní napadání s kontrolou prostoru");

            if (tempo >= 70) effects.Add("rychlé tempo zrychlí přechod do útoku, ale přináší více ztrát");
            else if (tempo <= 35) effects.Add("nižší tempo podporuje klidnou rozehrávku a kontrolu míče");

            if (width >= 70) effects.Add("široké rozestavení roztahuje obranu soupeře, ale otevírá kraje");
            else if (width <= 35) effects.Add("úzké rozestavení zahušťuje střed hřiště");

            if (defensiveLine >= 70) effects.Add("vysoká obranná linie zkracuje hřiště, ale riskuje míče za obranu");
            else if (defensiveLine <= 35) effects.Add("hlubší obrana chrání prostor za stopery");

            if (mentality >= 75) effects.Add("útočná mentalita posílá více hráčů dopředu");
            else if (mentality <= 30) effects.Add("defenzivní mentalita upřednostňuje bezpečí a rychlé protiútoky");
            else effects.Add("vyvážená mentalita drží rozumnou rovnováhu mezi útokem a obranou");
            return string.Join(". ", effects) + ".";
        }

        private static Button CreateTacticalChoiceButton(string label, Action onClick)
        {
            var button = new Button(onClick) { text = label };
            button.style.minHeight = 42;
            button.style.minWidth = 86;
            button.style.flexGrow = 1;
            button.style.marginRight = 4;
            button.style.marginBottom = 4;
            button.style.paddingLeft = 9;
            button.style.paddingRight = 9;
            button.style.borderTopLeftRadius = 10;
            button.style.borderTopRightRadius = 10;
            button.style.borderBottomLeftRadius = 10;
            button.style.borderBottomRightRadius = 10;
            button.style.backgroundColor = TactiqonUiTheme.SurfaceRaised;
            button.style.color = TactiqonUiTheme.Text;
            button.style.borderTopWidth = 1;
            button.style.borderBottomWidth = 1;
            button.style.borderLeftWidth = 1;
            button.style.borderRightWidth = 1;
            button.style.borderTopColor = TactiqonUiTheme.Border;
            button.style.borderBottomColor = TactiqonUiTheme.Border;
            button.style.borderLeftColor = TactiqonUiTheme.Border;
            button.style.borderRightColor = TactiqonUiTheme.Border;
            button.style.unityFontStyleAndWeight = FontStyle.Bold;
            return button;
        }

        private static void StyleTacticalChoiceButtons(IReadOnlyList<Button> buttons, int selectedIndex)
        {
            if (buttons == null) return;
            for (int i = 0; i < buttons.Count; i++)
            {
                bool active = i == selectedIndex;
                Button button = buttons[i];
                button.style.backgroundColor = active ? TactiqonUiTheme.Orange : TactiqonUiTheme.SurfaceRaised;
                button.style.color = active ? Color.white : TactiqonUiTheme.Text;
                button.style.borderTopWidth = active ? 2 : 1;
                button.style.borderBottomWidth = active ? 2 : 1;
                button.style.borderLeftWidth = active ? 2 : 1;
                button.style.borderRightWidth = active ? 2 : 1;
                button.style.borderTopColor = active ? TactiqonUiTheme.Orange : TactiqonUiTheme.Border;
                button.style.borderBottomColor = active ? TactiqonUiTheme.Orange : TactiqonUiTheme.Border;
                button.style.borderLeftColor = active ? TactiqonUiTheme.Orange : TactiqonUiTheme.Border;
                button.style.borderRightColor = active ? TactiqonUiTheme.Orange : TactiqonUiTheme.Border;
            }
        }

        private static List<string> BuildSuggestedLineup(IReadOnlyList<Player> eligible)
        {
            var selected = new List<Player>();
            AddSuggestedPlayers(eligible, selected, 1,
                player => player.PrimaryPosition == "Goalkeeper");
            AddSuggestedPlayers(eligible, selected, 4,
                player => player.PrimaryPosition == "Centre Back" || player.PrimaryPosition == "Full Back");
            AddSuggestedPlayers(eligible, selected, 3,
                player => player.PrimaryPosition == "Defensive Midfielder" ||
                    player.PrimaryPosition == "Central Midfielder" ||
                    player.PrimaryPosition == "Attacking Midfielder");
            AddSuggestedPlayers(eligible, selected, 3,
                player => player.PrimaryPosition == "Winger" || player.PrimaryPosition == "Striker");
            AddSuggestedPlayers(eligible, selected, 11 - selected.Count, player => true);
            return selected.Take(11).Select(player => player.Id).ToList();
        }

        private static void AddSuggestedPlayers(IReadOnlyList<Player> eligible,
            List<Player> selected, int count, Func<Player, bool> predicate)
        {
            foreach (Player player in eligible.Where(player => !selected.Contains(player) && predicate(player))
                .OrderByDescending(player => player.OverallRating))
            {
                if (count <= 0) break;
                selected.Add(player);
                count--;
            }
        }

        private static MatchPlayerRole DefaultTacticalRole(string primaryPosition)
        {
            switch (primaryPosition)
            {
                case "Goalkeeper": return MatchPlayerRole.Goalkeeper;
                case "Centre Back": return MatchPlayerRole.CentreBack;
                case "Full Back": return MatchPlayerRole.FullBack;
                case "Defensive Midfielder": return MatchPlayerRole.DefensiveMidfielder;
                case "Attacking Midfielder": return MatchPlayerRole.AttackingMidfielder;
                case "Winger": return MatchPlayerRole.Winger;
                case "Striker": return MatchPlayerRole.Striker;
                default: return MatchPlayerRole.CentralMidfielder;
            }
        }

        private static MatchFormation FormationFromName(string name)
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

        private static void EnableTacticalDrag(VisualElement card, string playerId,
            Action onClick, Action<string, string> movePlayer)
        {
            card.userData = playerId;
            card.AddToClassList("tactiqon-player-card");
            Vector2 pointerStart = Vector2.zero;
            int capturedPointerId = -1;
            VisualElement hoveredTarget = null;
            Color originalTargetBackground = Color.clear;
            Color originalTargetBorder = Color.clear;
            float originalTargetBorderWidth = 2f;

            Action clearDropTarget = () =>
            {
                if (hoveredTarget == null) return;
                hoveredTarget.style.backgroundColor = originalTargetBackground;
                hoveredTarget.style.borderTopColor = originalTargetBorder;
                hoveredTarget.style.borderTopWidth = originalTargetBorderWidth;
                hoveredTarget = null;
            };

            Func<Vector2, VisualElement> findTarget = position =>
            {
                if (card.panel == null) return null;
                // Use world-space card bounds rather than panel picking. This remains
                // reliable while the dragged element owns pointer capture on touch devices.
                foreach (VisualElement candidate in card.panel.visualTree
                    .Query<VisualElement>(className: "tactiqon-player-card").ToList())
                {
                    if (candidate == card || !candidate.worldBound.Contains(position) ||
                        !(candidate.userData is string targetPlayerId) || targetPlayerId == playerId)
                        continue;
                    if (card.ClassListContains("tactiqon-live-bench-player") &&
                        !candidate.ClassListContains("tactiqon-live-pitch-player"))
                        continue;
                    return candidate;
                }
                return null;
            };

            card.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (capturedPointerId >= 0) return;
                pointerStart = evt.position;
                capturedPointerId = evt.pointerId;
                card.CapturePointer(capturedPointerId);
                evt.StopPropagation();
            });
            card.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (capturedPointerId != evt.pointerId || card.panel == null ||
                    Vector2.Distance(pointerStart, (Vector2)evt.position) < 12f)
                    return;

                VisualElement target = findTarget((Vector2)evt.position);
                if (target == hoveredTarget) return;
                clearDropTarget();
                if (target == null) return;

                hoveredTarget = target;
                originalTargetBackground = target.resolvedStyle.backgroundColor;
                originalTargetBorder = target.resolvedStyle.borderTopColor;
                originalTargetBorderWidth = target.resolvedStyle.borderTopWidth;
                target.style.backgroundColor = Color.Lerp(originalTargetBackground,
                    TactiqonUiTheme.Orange, 0.24f);
                target.style.borderTopColor = TactiqonUiTheme.Orange;
                target.style.borderTopWidth = 4;
            });
            card.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (capturedPointerId != evt.pointerId) return;
                int pointerId = capturedPointerId;
                bool moved = Vector2.Distance(pointerStart, (Vector2)evt.position) >= 12f;

                // Release capture before picking the element under the finger. Picking
                // while this card owns capture can return the dragged card itself.
                capturedPointerId = -1;
                if (card.HasPointerCapture(pointerId)) card.ReleasePointer(pointerId);
                VisualElement target = moved ? findTarget((Vector2)evt.position) : null;
                clearDropTarget();

                if (moved)
                {
                    if (target != null && target.userData is string targetPlayerId)
                        movePlayer(playerId, targetPlayerId);
                }
                else
                {
                    onClick?.Invoke();
                }
                evt.StopPropagation();
            });
            card.RegisterCallback<PointerCancelEvent>(evt =>
            {
                if (capturedPointerId != evt.pointerId) return;
                int pointerId = capturedPointerId;
                capturedPointerId = -1;
                if (card.HasPointerCapture(pointerId)) card.ReleasePointer(pointerId);
                clearDropTarget();
            });
        }

        private static Vector2 PortraitPitchPosition(MatchPitchPoint point, bool managedIsHome)
        {
            float vertical = managedIsHome ? 1f - point.X : point.X;
            return new Vector2(managedIsHome ? point.Y : 1f - point.Y,
                0.12f + vertical * 0.76f);
        }

        private static void RefreshLiveMatchPlayerCard(VisualElement card,
            MatchPlayerPerformance performance)
        {
            Label rating = card.Q<Label>(className: "tactiqon-live-match-rating");
            Label detail = card.Q<Label>(className: "tactiqon-live-match-detail");
            Label contribution = card.Q<Label>(className: "tactiqon-live-match-contribution");
            if (rating != null)
            {
                rating.text = performance.MinutesPlayed <= 0
                    ? "—" : performance.Rating.ToString("0.0");
                Color ratingColor = performance.MinutesPlayed <= 0
                    ? TactiqonUiTheme.Muted
                    : performance.Rating >= 7.0m ? TactiqonUiTheme.Green
                    : performance.Rating >= 6.0m ? TactiqonUiTheme.Yellow
                    : TactiqonUiTheme.Red;
                rating.style.color = ratingColor;
                rating.style.backgroundColor = new Color(
                    ratingColor.r * 0.20f, ratingColor.g * 0.20f,
                    ratingColor.b * 0.20f, 1f);
            }
            if (detail != null)
                detail.text = TacticalPositionName(PositionName(performance.Player.PrimaryPosition)) +
                    " • " + performance.MinutesPlayed + "'";
            if (contribution != null)
            {
                contribution.text = performance.Goals + " G  •  " + performance.Assists + " A";
                contribution.style.display = performance.Goals > 0 || performance.Assists > 0
                    ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private static void AddPitchMarkings(VisualElement pitch)
        {
            Color lineColor = new Color(0.92f, 0.97f, 0.93f, 0.32f);
            // Alternating grass bands create a clear, professional top-down pitch
            // without relying on external artwork or reducing card contrast.
            for (int i = 0; i < 8; i++)
            {
                var grassBand = new VisualElement();
                grassBand.pickingMode = PickingMode.Ignore;
                grassBand.style.position = Position.Absolute;
                grassBand.style.left = Length.Percent(0);
                grassBand.style.right = Length.Percent(0);
                grassBand.style.top = Length.Percent(i * 12.5f);
                grassBand.style.height = Length.Percent(12.5f);
                grassBand.style.backgroundColor = i % 2 == 0
                    ? new Color(0.12f, 0.34f, 0.24f, 0.28f)
                    : new Color(0.025f, 0.14f, 0.095f, 0.12f);
                pitch.Add(grassBand);
            }

            var halfway = new VisualElement();
            halfway.pickingMode = PickingMode.Ignore;
            halfway.style.position = Position.Absolute;
            halfway.style.left = Length.Percent(3);
            halfway.style.right = Length.Percent(3);
            halfway.style.top = Length.Percent(50);
            halfway.style.height = 1;
            halfway.style.backgroundColor = lineColor;
            pitch.Add(halfway);

            var centreCircle = new VisualElement();
            centreCircle.pickingMode = PickingMode.Ignore;
            centreCircle.style.position = Position.Absolute;
            centreCircle.style.width = 72;
            centreCircle.style.height = 72;
            centreCircle.style.left = Length.Percent(50);
            centreCircle.style.top = Length.Percent(50);
            centreCircle.style.marginLeft = -36;
            centreCircle.style.marginTop = -36;
            centreCircle.style.borderTopWidth = 1;
            centreCircle.style.borderBottomWidth = 1;
            centreCircle.style.borderLeftWidth = 1;
            centreCircle.style.borderRightWidth = 1;
            centreCircle.style.borderTopColor = lineColor;
            centreCircle.style.borderBottomColor = lineColor;
            centreCircle.style.borderLeftColor = lineColor;
            centreCircle.style.borderRightColor = lineColor;
            centreCircle.style.borderTopLeftRadius = 36;
            centreCircle.style.borderTopRightRadius = 36;
            centreCircle.style.borderBottomLeftRadius = 36;
            centreCircle.style.borderBottomRightRadius = 36;
            pitch.Add(centreCircle);

            var topPenaltyArea = new VisualElement();
            topPenaltyArea.pickingMode = PickingMode.Ignore;
            topPenaltyArea.style.position = Position.Absolute;
            topPenaltyArea.style.left = Length.Percent(29);
            topPenaltyArea.style.top = 0;
            topPenaltyArea.style.width = Length.Percent(42);
            topPenaltyArea.style.height = Length.Percent(13);
            topPenaltyArea.style.borderBottomWidth = 1;
            topPenaltyArea.style.borderLeftWidth = 1;
            topPenaltyArea.style.borderRightWidth = 1;
            topPenaltyArea.style.borderBottomColor = lineColor;
            topPenaltyArea.style.borderLeftColor = lineColor;
            topPenaltyArea.style.borderRightColor = lineColor;
            pitch.Add(topPenaltyArea);

            var bottomPenaltyArea = new VisualElement();
            bottomPenaltyArea.pickingMode = PickingMode.Ignore;
            bottomPenaltyArea.style.position = Position.Absolute;
            bottomPenaltyArea.style.left = Length.Percent(29);
            bottomPenaltyArea.style.bottom = 0;
            bottomPenaltyArea.style.width = Length.Percent(42);
            bottomPenaltyArea.style.height = Length.Percent(13);
            bottomPenaltyArea.style.borderTopWidth = 1;
            bottomPenaltyArea.style.borderLeftWidth = 1;
            bottomPenaltyArea.style.borderRightWidth = 1;
            bottomPenaltyArea.style.borderTopColor = lineColor;
            bottomPenaltyArea.style.borderLeftColor = lineColor;
            bottomPenaltyArea.style.borderRightColor = lineColor;
            pitch.Add(bottomPenaltyArea);
        }

        private static VisualElement CreateTacticalStepControl(string label, int initialValue,
            Action<int> onChanged)
        {
            int value = Mathf.Clamp(initialValue, 1, 100);
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.minHeight = 54;
            row.style.marginBottom = 5;
            row.style.paddingLeft = 8;
            row.style.paddingRight = 8;
            row.style.backgroundColor = TactiqonUiTheme.SurfaceRaised;
            row.style.borderTopLeftRadius = 10;
            row.style.borderTopRightRadius = 10;
            row.style.borderBottomLeftRadius = 10;
            row.style.borderBottomRightRadius = 10;

            var title = new Label(label);
            title.style.color = TactiqonUiTheme.Text;
            title.style.fontSize = 13;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.flexGrow = 1;
            title.style.minWidth = 0;
            row.Add(title);

            var valueLabel = new Label(value.ToString());
            valueLabel.style.color = TactiqonUiTheme.Orange;
            valueLabel.style.fontSize = 17;
            valueLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            valueLabel.style.width = 36;
            valueLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            row.Add(valueLabel);

            Button CreateStepButton(string symbol, int delta)
            {
                var button = new Button(() =>
                {
                    value = Mathf.Clamp(value + delta, 1, 100);
                    valueLabel.text = value.ToString();
                    onChanged?.Invoke(value);
                }) { text = symbol };
                button.style.width = 46;
                button.style.height = 44;
                button.style.minWidth = 46;
                button.style.minHeight = 44;
                button.style.marginLeft = 3;
                button.style.marginRight = 3;
                button.style.paddingLeft = 0;
                button.style.paddingRight = 0;
                button.style.backgroundColor = TactiqonUiTheme.Surface;
                button.style.color = TactiqonUiTheme.Text;
                button.style.fontSize = 20;
                button.style.unityFontStyleAndWeight = FontStyle.Bold;
                button.style.borderTopWidth = 1;
                button.style.borderBottomWidth = 1;
                button.style.borderLeftWidth = 1;
                button.style.borderRightWidth = 1;
                button.style.borderTopColor = TactiqonUiTheme.Border;
                button.style.borderBottomColor = TactiqonUiTheme.Border;
                button.style.borderLeftColor = TactiqonUiTheme.Border;
                button.style.borderRightColor = TactiqonUiTheme.Border;
                return button;
            }

            row.Add(CreateStepButton("−", -5));
            row.Add(CreateStepButton("+", 5));
            return row;
        }

        private static void AddTacticsPitchLine(VisualElement pitch, IReadOnlyList<Player> players,
            ITactiqonUiDataSource data, string lineLabel, string selectedPlayerId,
            Action<string> selectPlayer, Action<string, string> movePlayer)
        {
            if (players == null || players.Count == 0) return;
            var label = new Label(lineLabel);
            label.style.color = new Color(0.78f, 0.9f, 0.82f, 0.9f);
            label.style.fontSize = 11;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.marginTop = 5;
            pitch.Add(label);

            var line = new VisualElement();
            line.style.flexDirection = FlexDirection.Row;
            line.style.justifyContent = Justify.Center;
            line.style.alignItems = Align.Stretch;
            line.style.flexWrap = Wrap.NoWrap;
            line.style.justifyContent = Justify.Center;
            line.style.marginTop = 5;
            line.style.marginBottom = 5;
            line.style.paddingLeft = 2;
            line.style.paddingRight = 2;
            foreach (Player player in players)
            {
                VisualElement card = CreateTacticalPlayerCard(player, data,
                    selectedPlayerId == player.Id, true,
                    () => selectPlayer(player.Id), movePlayer);
                card.style.flexGrow = 1;
                card.style.flexShrink = 1;
                card.style.minWidth = 0;
                card.style.maxWidth = 96;
                card.style.flexBasis = 0;
                card.style.marginLeft = 1;
                card.style.marginRight = 1;
                line.Add(card);
            }
            pitch.Add(line);
        }

        private static VisualElement CreateTacticalPlayerCard(Player player,
            ITactiqonUiDataSource data, bool selected, bool compact,
            Action onClick, Action<string, string> movePlayer)
        {
            Color tierColor = PlayerCardTierColor(player.OverallRating);
            Color tierBackground = PlayerCardTierBackground(player.OverallRating);
            var card = new VisualElement();
            card.pickingMode = PickingMode.Position;
            card.style.flexDirection = FlexDirection.Column;
            card.style.alignItems = Align.Stretch;
            card.style.justifyContent = Justify.FlexStart;
            card.style.paddingLeft = compact ? 7 : 5;
            card.style.paddingRight = compact ? 7 : 5;
            card.style.paddingTop = compact ? 5 : 6;
            card.style.paddingBottom = compact ? 5 : 6;
            card.style.backgroundColor = tierBackground;
            card.style.borderTopWidth = selected ? 3 : 2;
            card.style.borderBottomWidth = 2;
            card.style.borderLeftWidth = 2;
            card.style.borderRightWidth = 2;
            card.style.borderTopColor = selected ? TactiqonUiTheme.Orange : tierColor;
            card.style.borderBottomColor = tierColor;
            card.style.borderLeftColor = tierColor;
            card.style.borderRightColor = tierColor;
            card.style.borderTopLeftRadius = 11;
            card.style.borderTopRightRadius = 11;
            card.style.borderBottomLeftRadius = 11;
            card.style.borderBottomRightRadius = 11;
            card.style.opacity = selected ? 1f : 0.96f;

            var top = new VisualElement();
            top.style.flexDirection = FlexDirection.Row;
            top.style.alignItems = Align.Center;
            top.style.justifyContent = Justify.SpaceBetween;
            top.style.marginBottom = compact ? 3 : 5;

            var ratingBadge = new VisualElement();
            ratingBadge.style.backgroundColor = tierColor;
            ratingBadge.style.borderTopLeftRadius = 5;
            ratingBadge.style.borderTopRightRadius = 5;
            ratingBadge.style.borderBottomLeftRadius = 5;
            ratingBadge.style.borderBottomRightRadius = 5;
            ratingBadge.style.paddingLeft = compact ? 5 : 7;
            ratingBadge.style.paddingRight = compact ? 5 : 7;
            ratingBadge.style.paddingTop = 1;
            ratingBadge.style.paddingBottom = 1;
            var rating = new Label(player.OverallRating.ToString());
            rating.style.color = new Color(0.10f, 0.10f, 0.12f, 1f);
            rating.style.unityFontStyleAndWeight = FontStyle.Bold;
            rating.style.fontSize = compact ? 15 : 18;
            ratingBadge.Add(rating);
            top.Add(ratingBadge);

            var tier = new Label(PlayerCardTierName(player.OverallRating));
            tier.style.color = tierColor;
            tier.style.fontSize = compact ? 8 : 9;
            tier.style.unityFontStyleAndWeight = FontStyle.Bold;
            tier.style.unityTextAlign = TextAnchor.MiddleRight;
            top.Add(tier);
            card.Add(top);

            var name = new Label(compact ? TacticalPlayerName(player.FullName) : player.FullName);
            card.tooltip = player.FullName;
            name.style.color = TactiqonUiTheme.Text;
            name.style.fontSize = compact ? 12 : 13;
            name.style.unityFontStyleAndWeight = FontStyle.Bold;
            name.style.unityTextAlign = TextAnchor.MiddleCenter;
            name.style.whiteSpace = WhiteSpace.Normal;
            name.style.maxHeight = compact ? 27 : 30;
            name.style.marginBottom = 2;
            card.Add(name);

            ClubPlayerTacticalInstruction savedInstruction =
                data.GetPlayerTacticalInstruction(player.Id);
            string displayedRole = savedInstruction == null
                ? PositionName(player.PrimaryPosition)
                : TacticalRoleName(savedInstruction.Role);
            var position = new Label(compact ? TacticalPositionName(displayedRole) : displayedRole);
            position.style.color = TactiqonUiTheme.Muted;
            position.style.fontSize = 10;
            position.style.unityTextAlign = TextAnchor.MiddleCenter;
            position.style.whiteSpace = WhiteSpace.Normal;
            position.style.marginBottom = compact ? 2 : 4;
            card.Add(position);

            int fitnessValue = Mathf.Clamp(player.Condition.Fitness, 0, 100);
            bool available = player.Condition.IsMatchFit;
            var fitness = new Label((available ? "KONDICE " : "NEDOSTUPNÝ • ") +
                fitnessValue + " %");
            fitness.style.color = available
                ? TactiqonUiTheme.ConditionColor(fitnessValue) : TactiqonUiTheme.Red;
            fitness.style.fontSize = compact ? 9 : 10;
            fitness.style.unityFontStyleAndWeight = FontStyle.Bold;
            fitness.style.unityTextAlign = TextAnchor.MiddleCenter;
            fitness.style.marginBottom = 3;
            card.Add(fitness);

            var track = new VisualElement();
            track.style.height = 5;
            track.style.backgroundColor = new Color(0.04f, 0.05f, 0.06f, 0.8f);
            track.style.borderTopLeftRadius = 3;
            track.style.borderTopRightRadius = 3;
            track.style.borderBottomLeftRadius = 3;
            track.style.borderBottomRightRadius = 3;
            var fill = new VisualElement();
            fill.style.height = Length.Percent(100);
            fill.style.width = Length.Percent(fitnessValue);
            fill.style.backgroundColor = available
                ? TactiqonUiTheme.ConditionColor(fitnessValue) : TactiqonUiTheme.Red;
            fill.style.borderTopLeftRadius = 3;
            fill.style.borderTopRightRadius = 3;
            fill.style.borderBottomLeftRadius = 3;
            fill.style.borderBottomRightRadius = 3;
            track.Add(fill);
            card.Add(track);

            EnableTacticalDrag(card, player.Id, onClick, movePlayer);
            return card;
        }

        private static string TacticalPlayerName(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName)) return "Hráč";
            string[] parts = fullName.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) return fullName.Length > 13 ? fullName.Substring(0, 12) + "…" : fullName;
            string surname = parts[parts.Length - 1];
            if (surname.Length <= 13) return surname;
            return char.ToUpperInvariant(parts[0][0]) + ". " + surname.Substring(0, 10) + "…";
        }

        private static string TacticalPositionName(string position)
        {
            switch (position)
            {
                case "Brankář": return "BR";
                case "Stoper": return "SO";
                case "Krajní obránce": return "OB";
                case "Defenzivní záložník": return "DZ";
                case "Střední záložník": return "SZ";
                case "Ofenzivní záložník": return "OZ";
                case "Křídelník": return "KŘ";
                case "Útočník": return "ÚT";
                default: return position;
            }
        }

        private static string PlayerCardTierName(int overall)
        {
            if (overall >= 90) return "ELITA";
            if (overall >= 85) return "ZLATO";
            if (overall >= 80) return "STŘÍBRO";
            if (overall >= 70) return "BRONZ";
            if (overall >= 60) return "MODRÁ";
            return "STANDARD";
        }

        private static string TacticalRoleName(string role)
        {
            switch (role)
            {
                case "Goalkeeper": return "Brankář";
                case "CentreBack": return "Stoper";
                case "FullBack": return "Krajní obránce";
                case "DefensiveMidfielder": return "Defenzivní záložník";
                case "CentralMidfielder": return "Střední záložník";
                case "AttackingMidfielder": return "Ofenzivní záložník";
                case "Winger": return "Křídelník";
                case "Striker": return "Útočník";
                default: return "Univerzál";
            }
        }

        private static string TacticalFocusName(string focus)
        {
            switch (focus)
            {
                case "Attack": return "ÚTOK";
                case "Defend": return "OBRANA";
                case "HoldPosition": return "DRŽET POZICI";
                case "Roam": return "VOLNÝ POHYB";
                case "Press": return "NAPADAT";
                default: return "VYVÁŽENĚ";
            }
        }

        private static Color PlayerCardTierColor(int overall)
        {
            if (overall >= 90) return TactiqonUiTheme.Purple;
            if (overall >= 85) return TactiqonUiTheme.Gold;
            if (overall >= 80) return TactiqonUiTheme.Silver;
            if (overall >= 70) return TactiqonUiTheme.Bronze;
            if (overall >= 60) return TactiqonUiTheme.Blue;
            return new Color(0.57f, 0.60f, 0.65f, 1f);
        }

        private static Color PlayerCardTierBackground(int overall)
        {
            if (overall >= 90) return new Color(0.22f, 0.13f, 0.31f, 1f);
            if (overall >= 85) return new Color(0.30f, 0.22f, 0.08f, 1f);
            if (overall >= 80) return new Color(0.22f, 0.25f, 0.29f, 1f);
            if (overall >= 70) return new Color(0.29f, 0.17f, 0.10f, 1f);
            if (overall >= 60) return new Color(0.10f, 0.19f, 0.30f, 1f);
            return new Color(0.16f, 0.17f, 0.20f, 1f);
        }

                private static void BuildMatches(VisualElement page, ITactiqonUiDataSource data, Action<TactiqonScreen> navigate)
        {
            page.Add(TactiqonUiTheme.Heading("Zápasy", 25));
            page.Add(TactiqonUiTheme.MutedLabel(data.CompetitionName + " • " + data.SeasonLabel));

            if (!data.HasMatchPlayback)
            {
                var upcoming = Card(true);
                upcoming.Add(TactiqonUiTheme.MutedLabel("NÁSLEDUJÍCÍ UTKÁNÍ"));
                var fixture = TactiqonUiTheme.Row();
                fixture.style.alignItems = Align.Center;
                fixture.style.justifyContent = Justify.SpaceBetween;
                var homeName = TactiqonUiTheme.Heading(data.ClubName, 16);
                homeName.style.flexGrow = 1;
                homeName.style.minWidth = 0;
                homeName.style.whiteSpace = WhiteSpace.Normal;
                homeName.style.unityTextAlign = TextAnchor.MiddleCenter;
                var versus = TactiqonUiTheme.Heading("VS", 13);
                versus.style.color = TactiqonUiTheme.Orange;
                versus.style.marginLeft = 8;
                versus.style.marginRight = 8;
                var awayName = TactiqonUiTheme.Heading(data.NextOpponent, 16);
                awayName.style.flexGrow = 1;
                awayName.style.minWidth = 0;
                awayName.style.whiteSpace = WhiteSpace.Normal;
                awayName.style.unityTextAlign = TextAnchor.MiddleCenter;
                fixture.Add(homeName);
                fixture.Add(versus);
                fixture.Add(awayName);
                upcoming.Add(fixture);
                upcoming.Add(TactiqonUiTheme.MutedLabel(data.NextMatchLabel));
                if (data.HasNextMatchday)
                {
                    bool nextIsLeagueRound = data.NextMatchLabel.Contains("DOMA") ||
                        data.NextMatchLabel.Contains("VENKU");
                    upcoming.Add(TactiqonUiTheme.ActionButton(
                        nextIsLeagueRound ? "Odehrát celé ligové kolo" : "Pokračovat v kalendáři", () =>
                    {
                        data.PlayNextMatchday();
                        navigate(TactiqonScreen.Matches);
                    }, true));
                    upcoming.Add(TactiqonUiTheme.MutedLabel(
                        "Zpracují se všechny soutěže naplánované na daný týden. V týdnech bez utkání se posune kariérní kalendář."));
                }
                else
                {
                    upcoming.Add(TactiqonUiTheme.MutedLabel("V této sezoně už nejsou naplánované další zápasy ani kalendářní týdny."));
                }
                page.Add(upcoming);
            }
            else
            {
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
                var scoreboard = TactiqonUiTheme.Row();
                scoreboard.style.alignItems = Align.Center;
                scoreboard.style.justifyContent = Justify.SpaceBetween;
                scoreboard.style.backgroundColor = TactiqonUiTheme.SurfaceRaised;
                scoreboard.style.borderTopLeftRadius = 13;
                scoreboard.style.borderTopRightRadius = 13;
                scoreboard.style.borderBottomLeftRadius = 13;
                scoreboard.style.borderBottomRightRadius = 13;
                scoreboard.style.paddingLeft = 10;
                scoreboard.style.paddingRight = 10;
                scoreboard.style.paddingTop = 12;
                scoreboard.style.paddingBottom = 12;
                scoreboard.style.minHeight = 86;
                var homeScoreName = new Label(data.MatchHomeName);
                string displayedHomeName = data.MatchHomeName;
                string displayedAwayName = data.MatchAwayName;
                homeScoreName.style.flexGrow = 1;
                homeScoreName.style.minWidth = 0;
                homeScoreName.style.whiteSpace = WhiteSpace.Normal;
                homeScoreName.style.color = TactiqonUiTheme.Text;
                homeScoreName.style.unityFontStyleAndWeight = FontStyle.Bold;
                homeScoreName.style.fontSize = 14;
                homeScoreName.style.unityTextAlign = TextAnchor.MiddleCenter;
                scoreLabel = new Label(data.MatchHomeGoals + " : " + data.MatchAwayGoals);
                scoreLabel.style.fontSize = 32;
                scoreLabel.style.minWidth = 92;
                scoreLabel.style.unityFontStyleAndWeight = UnityEngine.FontStyle.Bold;
                scoreLabel.style.color = TactiqonUiTheme.Orange;
                scoreLabel.style.marginLeft = 6;
                scoreLabel.style.marginRight = 6;
                scoreLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
                var awayScoreName = new Label(data.MatchAwayName);
                awayScoreName.style.flexGrow = 1;
                awayScoreName.style.minWidth = 0;
                awayScoreName.style.whiteSpace = WhiteSpace.Normal;
                awayScoreName.style.color = TactiqonUiTheme.Text;
                awayScoreName.style.unityFontStyleAndWeight = FontStyle.Bold;
                awayScoreName.style.fontSize = 14;
                awayScoreName.style.unityTextAlign = TextAnchor.MiddleCenter;
                scoreboard.Add(homeScoreName);
                scoreboard.Add(scoreLabel);
                scoreboard.Add(awayScoreName);
                match.Add(scoreboard);

                string phase = data.MatchPlaybackIsComplete ? "KONEC ZÁPASU" :
                    data.MatchPlaybackIsHalfTime ? "POLOČAS" : data.MatchPlaybackMinute + ". MINUTA";
                phaseLabel = TactiqonUiTheme.MutedLabel(phase + "  •  " + data.MatchPlaybackMinute + " / 90");
                phaseLabel.style.fontSize = 14;
                phaseLabel.style.color = data.MatchPlaybackIsComplete
                    ? TactiqonUiTheme.Green : TactiqonUiTheme.Orange;
                phaseLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
                phaseLabel.style.marginTop = 10;
                phaseLabel.style.marginBottom = 6;
                match.Add(phaseLabel);

                MatchEvent latestCommentary = data.MatchPlaybackEvents.LastOrDefault();
                Label commentaryLabel = TactiqonUiTheme.MutedLabel(latestCommentary == null
                    ? "Komentář čeká na první událost."
                    : latestCommentary.Minute + "'  •  " + latestCommentary.Description);
                commentaryLabel.style.whiteSpace = WhiteSpace.Normal;
                commentaryLabel.style.marginTop = 4;
                commentaryLabel.style.marginBottom = 8;
                commentaryLabel.style.paddingLeft = 11;
                commentaryLabel.style.paddingRight = 11;
                commentaryLabel.style.paddingTop = 10;
                commentaryLabel.style.paddingBottom = 10;
                commentaryLabel.style.backgroundColor = TactiqonUiTheme.SurfaceRaised;
                commentaryLabel.style.borderLeftWidth = 3;
                commentaryLabel.style.borderLeftColor = TactiqonUiTheme.Orange;
                commentaryLabel.style.color = TactiqonUiTheme.Text;
                match.Add(commentaryLabel);

                match.Add(TactiqonUiTheme.MutedLabel("Odehráno zápasů v tomto světovém kole: " +
                    data.LastMatchdayMatchCount));

                if (data.LivePitchFrame != null && data.MatchPitchTexture != null)
                {
                    var pitchCard = Card(true);
                    pitchCard.Add(TactiqonUiTheme.MutedLabel("ŽIVÝ ANIMOVANÝ PŘENOS • 2D HŘIŠTĚ"));
                    if (data.MatchPitchTexture != null)
                    {
                        var pitchFeed = new Image();
                        pitchFeed.image = data.MatchPitchTexture;
                        pitchFeed.scaleMode = UnityEngine.ScaleMode.ScaleToFit;
                        pitchFeed.style.width = Length.Percent(100);
                        pitchFeed.style.height = 190;
                        pitchFeed.style.backgroundColor = new UnityEngine.Color(0.035f, 0.11f, 0.075f, 1f);
                        pitchCard.Add(pitchFeed);
                    }
                    else
                    {
                        pitchCard.Add(TactiqonUiTheme.MutedLabel("Animovaný přenos hřiště není dostupný."));
                    }

                    var cameraModes = TactiqonUiTheme.Row();
                    cameraModes.style.flexWrap = Wrap.Wrap;
                    cameraModes.Add(TactiqonUiTheme.ActionButton("Celé hřiště", () =>
                        data.SetMatchPitchCameraMode(MatchPitchCameraMode.FullPitch)));
                    cameraModes.Add(TactiqonUiTheme.ActionButton("Sledovat míč", () =>
                        data.SetMatchPitchCameraMode(MatchPitchCameraMode.FollowBall)));
                    cameraModes.Add(TactiqonUiTheme.ActionButton("Taktický pohled", () =>
                        data.SetMatchPitchCameraMode(MatchPitchCameraMode.Tactical)));
                    pitchCard.Add(cameraModes);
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
                    match.Add(TactiqonUiTheme.MutedLabel("Přenos je řízen skutečnou minutovou simulací. O poločase se automaticky zastaví; výsledek se do tabulky zapíše až po závěrečném hvizdu."));
                }
                page.Add(match);

                var livePitchCards = new Dictionary<string, VisualElement>(StringComparer.Ordinal);
                var liveBenchCards = new Dictionary<string, VisualElement>(StringComparer.Ordinal);
                var liveOpponentMarkers = new Dictionary<string, VisualElement>(StringComparer.Ordinal);
                VisualElement livePitchSurface = null;
                VisualElement liveBallMarker = null;
                bool managedMatchIsHome = data.ManagedMatchTeamIsHome;

                if (!data.MatchPlaybackIsComplete)
                {
                    var livePerformances = data.MatchPlayerPerformances;
                    var performanceById = livePerformances.ToDictionary(item => item.Player.Id,
                        item => item, StringComparer.Ordinal);
                    MatchPitchFrame liveFrame = data.LivePitchFrame;
                    List<MatchPitchPlayerState> managedStates = liveFrame == null
                        ? new List<MatchPitchPlayerState>()
                        : liveFrame.Players.Where(player =>
                            player.IsHome == data.ManagedMatchTeamIsHome).ToList();
                    var activeStates = managedStates.Where(player => player.IsOnPitch).ToList();
                    var activeIds = new HashSet<string>(activeStates.Select(player => player.PlayerId),
                        StringComparer.Ordinal);

                    var squadCard = Card(true);
                    squadCard.Add(TactiqonUiTheme.Heading("TVÉ ROZESTAVENÍ", 18));
                    squadCard.Add(TactiqonUiTheme.MutedLabel(
                        "Tvé hráče vidíš jako barevné karty, soupeře jako modré body. Klepni na kartu pro individuální pokyny; náhradníka přetáhni na hráče, kterého chceš vystřídat."));
                    var livePitch = new VisualElement();
                    livePitch.style.flexDirection = FlexDirection.Column;
                    livePitch.style.justifyContent = Justify.SpaceAround;
                    livePitch.style.alignItems = Align.Stretch;
                    livePitch.style.backgroundColor = new Color(0.055f, 0.235f, 0.17f, 1f);
                    livePitch.style.borderTopWidth = 2;
                    livePitch.style.borderBottomWidth = 2;
                    livePitch.style.borderLeftWidth = 2;
                    livePitch.style.borderRightWidth = 2;
                    Color livePitchBorder = new Color(0.36f, 0.59f, 0.45f, 1f);
                    livePitch.style.borderTopColor = livePitchBorder;
                    livePitch.style.borderBottomColor = livePitchBorder;
                    livePitch.style.borderLeftColor = livePitchBorder;
                    livePitch.style.borderRightColor = livePitchBorder;
                    livePitch.style.borderTopLeftRadius = 12;
                    livePitch.style.borderTopRightRadius = 12;
                    livePitch.style.borderBottomLeftRadius = 12;
                    livePitch.style.borderBottomRightRadius = 12;
                    livePitch.style.paddingLeft = 4;
                    livePitch.style.paddingRight = 4;
                    livePitch.style.paddingTop = 7;
                    livePitch.style.paddingBottom = 7;
                    livePitch.style.minHeight = 390;
                    livePitch.style.position = Position.Relative;
                    AddPitchMarkings(livePitch);

                    livePitch.style.height = 470;
                    livePitch.style.minHeight = 470;
                    livePitch.style.maxHeight = 470;
                    livePitch.style.flexGrow = 0;
                    livePitch.style.flexShrink = 0;

                    livePitchSurface = livePitch;
                    // Opponents remain visible as compact blue markers; the managed
                    // eleven are full cards with ratings and rarity colors.
                    if (liveFrame != null)
                    {
                        foreach (MatchPitchPlayerState opponent in liveFrame.Players.Where(player =>
                            player.IsOnPitch && player.IsHome != data.ManagedMatchTeamIsHome))
                        {
                            Vector2 position = PortraitPitchPosition(opponent.Position, managedMatchIsHome);
                            var marker = new VisualElement();
                            marker.pickingMode = PickingMode.Ignore;
                            marker.style.position = Position.Absolute;
                            marker.style.left = Length.Percent(position.x * 100f);
                            marker.style.top = Length.Percent(position.y * 100f);
                            marker.style.width = 12;
                            marker.style.height = 12;
                            marker.style.marginLeft = -6;
                            marker.style.marginTop = -6;
                            marker.style.backgroundColor = new Color(0.16f, 0.62f, 0.96f, 0.95f);
                            marker.style.borderTopLeftRadius = 6;
                            marker.style.borderTopRightRadius = 6;
                            marker.style.borderBottomLeftRadius = 6;
                            marker.style.borderBottomRightRadius = 6;
                            livePitch.Add(marker);
                            liveOpponentMarkers[opponent.PlayerId] = marker;
                        }
                    }

                    List<Player> currentInstructionPlayers = data.MatchInstructionPlayers.ToList();
                    string selectedInstructionId = currentInstructionPlayers.FirstOrDefault(player =>
                        player.Id == data.SelectedMatchInstructionPlayerId)?.Id ??
                        currentInstructionPlayers.FirstOrDefault()?.Id;
                    foreach (MatchPitchPlayerState state in managedStates)
                    {
                        if (!performanceById.TryGetValue(state.PlayerId,
                            out MatchPlayerPerformance performance))
                            continue;
                        Vector2 position = PortraitPitchPosition(state.Position, managedMatchIsHome);
                        var card = CreateLiveMatchPlayerCard(performance, true, null,
                            playerId =>
                            {
                                data.SelectMatchInstructionPlayer(playerId);
                                navigate(TactiqonScreen.Matches);
                            });
                        card.style.position = Position.Absolute;
                        card.style.left = Length.Percent(position.x * 100f);
                        card.style.top = Length.Percent(position.y * 100f);
                        card.style.width = 74;
                        card.style.minWidth = 74;
                        card.style.maxWidth = 74;
                        card.style.minHeight = 82;
                        card.style.maxHeight = 88;
                        card.style.flexGrow = 0;
                        card.style.flexShrink = 0;
                        card.style.marginLeft = -37;
                        card.style.marginTop = -41;
                        card.style.display = state.IsOnPitch ? DisplayStyle.Flex : DisplayStyle.None;
                        livePitchCards[state.PlayerId] = card;
                        if (selectedInstructionId == performance.Player.Id)
                        {
                            card.style.borderTopWidth = 2;
                            card.style.borderBottomWidth = 2;
                            card.style.borderLeftWidth = 2;
                            card.style.borderRightWidth = 2;
                            card.style.borderTopColor = TactiqonUiTheme.Orange;
                            card.style.borderBottomColor = TactiqonUiTheme.Orange;
                            card.style.borderLeftColor = TactiqonUiTheme.Orange;
                            card.style.borderRightColor = TactiqonUiTheme.Orange;
                        }
                        livePitch.Add(card);
                        card.BringToFront();
                    }

                    if (liveFrame != null)
                    {
                        Vector2 ballPosition = PortraitPitchPosition(liveFrame.Ball, managedMatchIsHome);
                        var ballMarker = new VisualElement();
                        ballMarker.pickingMode = PickingMode.Ignore;
                        ballMarker.style.position = Position.Absolute;
                        ballMarker.style.left = Length.Percent(ballPosition.x * 100f);
                        ballMarker.style.top = Length.Percent(ballPosition.y * 100f);
                        ballMarker.style.width = 13;
                        ballMarker.style.height = 13;
                        ballMarker.style.marginLeft = -6.5f;
                        ballMarker.style.marginTop = -6.5f;
                        ballMarker.style.backgroundColor = new Color(1f, 0.82f, 0.22f, 1f);
                        ballMarker.style.borderTopLeftRadius = 7;
                        ballMarker.style.borderTopRightRadius = 7;
                        ballMarker.style.borderBottomLeftRadius = 7;
                        ballMarker.style.borderBottomRightRadius = 7;
                        liveBallMarker = ballMarker;
                        livePitch.Add(ballMarker);
                        ballMarker.BringToFront();
                    }

                    var opponentGoalLabel = new Label("SOUPEŘOVA BRANKA  ↑");
                    opponentGoalLabel.pickingMode = PickingMode.Ignore;
                    opponentGoalLabel.style.position = Position.Absolute;
                    opponentGoalLabel.style.left = 0;
                    opponentGoalLabel.style.right = 0;
                    opponentGoalLabel.style.top = 2;
                    opponentGoalLabel.style.color = new Color(0.88f, 0.96f, 0.90f, 0.9f);
                    opponentGoalLabel.style.fontSize = 8;
                    opponentGoalLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
                    opponentGoalLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
                    livePitch.Add(opponentGoalLabel);
                    opponentGoalLabel.BringToFront();

                    var ownGoalLabel = new Label("TVÁ BRANKA  ↓");
                    ownGoalLabel.pickingMode = PickingMode.Ignore;
                    ownGoalLabel.style.position = Position.Absolute;
                    ownGoalLabel.style.left = 0;
                    ownGoalLabel.style.right = 0;
                    ownGoalLabel.style.bottom = 2;
                    ownGoalLabel.style.color = new Color(0.88f, 0.96f, 0.90f, 0.9f);
                    ownGoalLabel.style.fontSize = 8;
                    ownGoalLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
                    ownGoalLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
                    livePitch.Add(ownGoalLabel);
                    ownGoalLabel.BringToFront();
                    squadCard.Add(livePitch);

                    var liveTactics = Card();
                    liveTactics.Add(TactiqonUiTheme.Heading("TÝMOVÁ TAKTIKA", 15));
                    int livePressing = data.TacticalPressing;
                    int liveTempo = data.TacticalTempo;
                    int liveWidth = data.TacticalWidth;
                    int liveLine = data.TacticalDefensiveLine;
                    int liveMentality = data.TacticalMentality;
                    var liveTacticsSummary = TactiqonUiTheme.MutedLabel(
                        DescribeTeamTactics(livePressing, liveTempo, liveWidth, liveLine, liveMentality));
                    liveTactics.Add(liveTacticsSummary);
                    AddTacticalPlanButtons(liveTactics, tactics =>
                    {
                        data.ApplyMatchTactics(tactics);
                        navigate(TactiqonScreen.Matches);
                    });
                    Action applyLiveTactics = () =>
                    {
                        data.ApplyMatchTactics(new MatchTactics(
                            livePressing, liveTempo, liveWidth, liveLine, liveMentality));
                        liveTacticsSummary.text = DescribeTeamTactics(
                            livePressing, liveTempo, liveWidth, liveLine, liveMentality);
                    };
                    liveTactics.Add(CreateTacticalStepControl("Presink", livePressing, value =>
                    {
                        livePressing = value;
                        applyLiveTactics();
                    }));
                    liveTactics.Add(CreateTacticalStepControl("Tempo", liveTempo, value =>
                    {
                        liveTempo = value;
                        applyLiveTactics();
                    }));
                    liveTactics.Add(CreateTacticalStepControl("Šířka", liveWidth, value =>
                    {
                        liveWidth = value;
                        applyLiveTactics();
                    }));
                    liveTactics.Add(CreateTacticalStepControl("Výška obrany", liveLine, value =>
                    {
                        liveLine = value;
                        applyLiveTactics();
                    }));
                    liveTactics.Add(CreateTacticalStepControl("Mentalita", liveMentality, value =>
                    {
                        liveMentality = value;
                        applyLiveTactics();
                    }));
                    squadCard.Add(liveTactics);

                    var individualInstructions = Card();
                    individualInstructions.Add(TactiqonUiTheme.Heading("INDIVIDUÁLNÍ POKYNY", 15));
                    individualInstructions.Add(TactiqonUiTheme.MutedLabel(
                        "Vyber kartu hráče na hřišti a uprav jeho roli i chování bez opuštění taktického hřiště."));
                    List<Player> instructionPlayers = data.MatchInstructionPlayers.ToList();
                    Player selectedInstructionPlayer = instructionPlayers.FirstOrDefault(player =>
                        player.Id == data.SelectedMatchInstructionPlayerId) ??
                        instructionPlayers.FirstOrDefault();
                    if (selectedInstructionPlayer == null)
                    {
                        individualInstructions.Add(TactiqonUiTheme.MutedLabel(
                            "Momentálně není dostupný žádný hráč na hřišti."));
                    }
                    else
                    {
                        individualInstructions.Add(TactiqonUiTheme.Heading(
                            selectedInstructionPlayer.FullName + " • OVR " +
                            selectedInstructionPlayer.OverallRating, 14));
                        MatchPlayerInstruction liveInstruction =
                            data.GetMatchPlayerInstruction(selectedInstructionPlayer.Id);
                        ClubPlayerTacticalInstruction savedInstruction =
                            data.GetPlayerTacticalInstruction(selectedInstructionPlayer.Id);
                        MatchPlayerRole selectedRole = liveInstruction?.Role ??
                            DefaultTacticalRole(selectedInstructionPlayer.PrimaryPosition);
                        MatchPlayerFocus selectedFocus = liveInstruction?.Focus ??
                            MatchPlayerFocus.Balanced;
                        if (liveInstruction == null && savedInstruction != null)
                        {
                            if (Enum.TryParse(savedInstruction.Role, out MatchPlayerRole savedRole))
                                selectedRole = savedRole;
                            if (Enum.TryParse(savedInstruction.Focus, out MatchPlayerFocus savedFocus))
                                selectedFocus = savedFocus;
                        }

                        individualInstructions.Add(TactiqonUiTheme.MutedLabel("ROLE HRÁČE"));
                        MatchPlayerRole[] roleOptions = Enum.GetValues(typeof(MatchPlayerRole))
                            .Cast<MatchPlayerRole>().ToArray();
                        var roleButtons = new List<Button>();
                        var roleRow = TactiqonUiTheme.Row();
                        roleRow.style.flexWrap = Wrap.Wrap;
                        for (int roleIndex = 0; roleIndex < roleOptions.Length; roleIndex++)
                        {
                            MatchPlayerRole role = roleOptions[roleIndex];
                            Button roleButton = CreateTacticalChoiceButton(
                                TacticalRoleName(role.ToString()), () =>
                                {
                                    data.ApplyMatchPlayerInstruction(selectedInstructionPlayer.Id,
                                        role, selectedFocus);
                                    navigate(TactiqonScreen.Matches);
                                });
                            roleButtons.Add(roleButton);
                            roleRow.Add(roleButton);
                        }
                        StyleTacticalChoiceButtons(roleButtons,
                            Array.IndexOf(roleOptions, selectedRole));
                        individualInstructions.Add(roleRow);

                        individualInstructions.Add(TactiqonUiTheme.MutedLabel("ZAMĚŘENÍ"));
                        MatchPlayerFocus[] focusOptions = Enum.GetValues(typeof(MatchPlayerFocus))
                            .Cast<MatchPlayerFocus>().ToArray();
                        var focusButtons = new List<Button>();
                        var focusRow = TactiqonUiTheme.Row();
                        focusRow.style.flexWrap = Wrap.Wrap;
                        for (int focusIndex = 0; focusIndex < focusOptions.Length; focusIndex++)
                        {
                            MatchPlayerFocus focus = focusOptions[focusIndex];
                            Button focusButton = CreateTacticalChoiceButton(
                                TacticalFocusName(focus.ToString()), () =>
                                {
                                    data.ApplyMatchPlayerInstruction(selectedInstructionPlayer.Id,
                                        selectedRole, focus);
                                    navigate(TactiqonScreen.Matches);
                                });
                            focusButtons.Add(focusButton);
                            focusRow.Add(focusButton);
                        }
                        StyleTacticalChoiceButtons(focusButtons,
                            Array.IndexOf(focusOptions, selectedFocus));
                        individualInstructions.Add(focusRow);
                    }
                    squadCard.Add(individualInstructions);

                    int substitutionsUsed = data.MatchPlannedSubstitutions.Count;
                    int substitutionsRemaining = Math.Max(0, 5 - substitutionsUsed);
                    squadCard.Add(TactiqonUiTheme.MutedLabel(
                        "Střídání: " + substitutionsRemaining + "/5 zbývá  •  " +
                        data.MatchSubstitutionWindowsUsed + "/3 přerušení využito"));
                    if (data.MatchPlannedSubstitutions.Count > 0)
                    {
                        foreach (PlannedSubstitution plan in data.MatchPlannedSubstitutions.OrderBy(item => item.Minute))
                        {
                            bool hasOff = performanceById.TryGetValue(plan.PlayerOffId,
                                out MatchPlayerPerformance off);
                            bool hasOn = performanceById.TryGetValue(plan.PlayerOnId,
                                out MatchPlayerPerformance on);
                            string offName = hasOff ? off.Player.FullName : plan.PlayerOffId;
                            string onName = hasOn ? on.Player.FullName : plan.PlayerOnId;
                            string offMetrics = hasOff
                                ? "OVR " + off.Player.OverallRating + " • kondice " + off.Player.Condition.Fitness + "%"
                                : "údaje nejsou dostupné";
                            string onMetrics = hasOn
                                ? "OVR " + on.Player.OverallRating + " • kondice " + on.Player.Condition.Fitness + "%"
                                : "údaje nejsou dostupné";
                            var comparison = Card();
                            comparison.style.marginTop = 5;
                            comparison.Add(TactiqonUiTheme.MutedLabel(
                                plan.Minute + "'  •  PLÁNOVANÉ STŘÍDÁNÍ"));
                            var comparisonRow = TactiqonUiTheme.Row();
                            comparisonRow.style.alignItems = Align.Center;
                            var outgoing = new VisualElement();
                            outgoing.style.flexGrow = 1;
                            outgoing.style.minWidth = 0;
                            outgoing.Add(TactiqonUiTheme.Heading("ODCHÁZÍ  " + offName, 12));
                            outgoing.Add(TactiqonUiTheme.MutedLabel(offMetrics));
                            var incoming = new VisualElement();
                            incoming.style.flexGrow = 1;
                            incoming.style.minWidth = 0;
                            incoming.Add(TactiqonUiTheme.Heading("PŘICHÁZÍ  " + onName, 12));
                            incoming.Add(TactiqonUiTheme.MutedLabel(onMetrics));
                            comparisonRow.Add(outgoing);
                            comparisonRow.Add(TactiqonUiTheme.StatusChip("→", TactiqonUiTheme.Orange));
                            comparisonRow.Add(incoming);
                            comparison.Add(comparisonRow);
                            squadCard.Add(comparison);
                        }
                    }

                    var benchCard = Card();
                    benchCard.Add(TactiqonUiTheme.Heading("NÁHRADNÍCI", 15));
                    benchCard.Add(TactiqonUiTheme.MutedLabel(
                        "Střídání proveď přetažením karty náhradníka na hráče, který opouští hřiště."));
                    benchCard.Add(TactiqonUiTheme.MutedLabel(data.MatchCanScheduleSubstitution
                        ? "Přetáhni kartu náhradníka na hráče na hřišti."
                        : "V tuto chvíli už nelze naplánovat další střídání."));
                    var benchRow = new VisualElement();
                    benchRow.style.flexDirection = FlexDirection.Row;
                    benchRow.style.flexWrap = Wrap.Wrap;
                    benchRow.style.justifyContent = Justify.Center;
                    foreach (Player reserve in data.MatchSubstitutionInOptions
                        .OrderByDescending(player => player.OverallRating))
                    {
                        if (!performanceById.TryGetValue(reserve.Id, out MatchPlayerPerformance performance))
                            continue;
                        Action<string, string> scheduleSubstitution = (incomingId, outgoingId) =>
                        {
                            if (!data.MatchCanScheduleSubstitution ||
                                !data.MatchSubstitutionOutOptions.Any(player => player.Id == outgoingId))
                                return;
                            data.QueueMatchSubstitution(outgoingId, incomingId);
                            navigate(TactiqonScreen.Matches);
                        };
                        var reserveCard = CreateLiveMatchPlayerCard(performance, false,
                            data.MatchCanScheduleSubstitution ? scheduleSubstitution : null);
                        reserveCard.style.flexGrow = 1;
                        reserveCard.style.flexShrink = 1;
                        reserveCard.style.minWidth = 100;
                        reserveCard.style.maxWidth = 210;
                        reserveCard.style.marginRight = 3;
                        reserveCard.style.marginBottom = 5;
                        benchRow.Add(reserveCard);
                        liveBenchCards[reserve.Id] = reserveCard;
                    }
                    benchCard.Add(benchRow);
                    squadCard.Add(benchCard);

                    var rosterStatusCard = Card();
                    rosterStatusCard.Add(TactiqonUiTheme.Heading("PŘEHLED HRÁČŮ V ZÁPASE", 16));
                    rosterStatusCard.Add(TactiqonUiTheme.MutedLabel(
                        "Aktuální sestava, nevyužití náhradníci a hráči, kteří už byli vystřídáni."));
                    var unusedSubstituteIds = new HashSet<string>(
                        data.MatchSubstitutionInOptions.Select(player => player.Id), StringComparer.Ordinal);
                    var pendingOffIds = new HashSet<string>(
                        data.MatchPlannedSubstitutions.Select(item => item.PlayerOffId), StringComparer.Ordinal);
                    var pendingOnIds = new HashSet<string>(
                        data.MatchPlannedSubstitutions.Select(item => item.PlayerOnId), StringComparer.Ordinal);
                    foreach (MatchPlayerPerformance performance in performanceById.Values
                        .OrderByDescending(item => activeIds.Contains(item.Player.Id))
                        .ThenByDescending(item => pendingOffIds.Contains(item.Player.Id))
                        .ThenByDescending(item => pendingOnIds.Contains(item.Player.Id))
                        .ThenByDescending(item => unusedSubstituteIds.Contains(item.Player.Id))
                        .ThenByDescending(item => item.Player.OverallRating))
                    {
                        Player matchPlayer = performance.Player;
                        bool isOnPitch = activeIds.Contains(matchPlayer.Id);
                        bool isUnusedSubstitute = unusedSubstituteIds.Contains(matchPlayer.Id);
                        bool isPendingOff = pendingOffIds.Contains(matchPlayer.Id);
                        bool isPendingOn = pendingOnIds.Contains(matchPlayer.Id);
                        string status = isOnPitch
                            ? isPendingOff ? "ODCHOD V PLÁNU" : "NA HŘIŠTI"
                            : isPendingOn ? "PŘÍCHOD V PLÁNU"
                            : isUnusedSubstitute ? "NÁHRADNÍK" : "VYSTŘÍDÁN";
                        Color statusColor = isPendingOff || isPendingOn ? TactiqonUiTheme.Yellow :
                            isOnPitch ? TactiqonUiTheme.Green :
                            isUnusedSubstitute ? TactiqonUiTheme.Blue : TactiqonUiTheme.Muted;
                        var playerRow = TactiqonUiTheme.Row();
                        playerRow.style.alignItems = Align.Center;
                        playerRow.style.justifyContent = Justify.SpaceBetween;
                        playerRow.style.paddingTop = 7;
                        playerRow.style.paddingBottom = 7;
                        playerRow.style.borderBottomWidth = 1;
                        playerRow.style.borderBottomColor = TactiqonUiTheme.Border;
                        var playerDetails = new VisualElement();
                        playerDetails.style.flexGrow = 1;
                        playerDetails.style.minWidth = 0;
                        playerDetails.Add(TactiqonUiTheme.Heading(
                            matchPlayer.FullName + "  •  " + PositionName(matchPlayer.PrimaryPosition), 13));
                        string liveRating = performance.MinutesPlayed > 0
                            ? performance.Rating.ToString("0.0") : "—";
                        playerDetails.Add(TactiqonUiTheme.MutedLabel(
                            "OVR " + matchPlayer.OverallRating + "  •  Kondice před zápasem " +
                            matchPlayer.Condition.Fitness + "%  •  " + performance.MinutesPlayed +
                            " min  •  Živá známka " + liveRating));
                        playerRow.Add(playerDetails);
                        playerRow.Add(TactiqonUiTheme.StatusChip(status, statusColor));
                        rosterStatusCard.Add(playerRow);
                    }
                    squadCard.Add(rosterStatusCard);
                    page.Add(squadCard);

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
                        AddMatchTimelineEvent(timeline, item);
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
                        MatchPitchFrame currentPitchFrame = data.LivePitchFrame;
                        if (livePitchSurface != null && currentPitchFrame != null)
                        {
                            Dictionary<string, MatchPlayerPerformance> currentPerformances =
                                data.MatchPlayerPerformances.ToDictionary(item => item.Player.Id,
                                    item => item, StringComparer.Ordinal);
                            foreach (MatchPitchPlayerState opponentState in currentPitchFrame.Players.Where(player =>
                                player.IsHome != managedMatchIsHome))
                            {
                                if (liveOpponentMarkers.TryGetValue(opponentState.PlayerId,
                                    out VisualElement opponentMarker))
                                {
                                    opponentMarker.style.display = opponentState.IsOnPitch
                                        ? DisplayStyle.Flex : DisplayStyle.None;
                                    if (opponentState.IsOnPitch)
                                    {
                                        Vector2 opponentPosition = PortraitPitchPosition(
                                            opponentState.Position, managedMatchIsHome);
                                        opponentMarker.style.left = Length.Percent(opponentPosition.x * 100f);
                                        opponentMarker.style.top = Length.Percent(opponentPosition.y * 100f);
                                    }
                                }
                            }
                            foreach (MatchPitchPlayerState state in currentPitchFrame.Players.Where(player =>
                                player.IsHome == managedMatchIsHome))
                            {
                                if (livePitchCards.TryGetValue(state.PlayerId, out VisualElement playerCard))
                                {
                                    playerCard.style.display = state.IsOnPitch
                                        ? DisplayStyle.Flex : DisplayStyle.None;
                                    if (state.IsOnPitch)
                                    {
                                        Vector2 position = PortraitPitchPosition(
                                            state.Position, managedMatchIsHome);
                                        playerCard.style.left = Length.Percent(position.x * 100f);
                                        playerCard.style.top = Length.Percent(position.y * 100f);
                                    }
                                    if (currentPerformances.TryGetValue(state.PlayerId,
                                        out MatchPlayerPerformance currentPerformance))
                                        RefreshLiveMatchPlayerCard(playerCard, currentPerformance);
                                }
                                if (liveBenchCards.TryGetValue(state.PlayerId,
                                    out VisualElement reserveCard))
                                    reserveCard.style.display = state.IsOnPitch
                                        ? DisplayStyle.None : DisplayStyle.Flex;
                            }

                            if (liveBallMarker != null)
                            {
                                Vector2 ballPosition = PortraitPitchPosition(
                                    currentPitchFrame.Ball, managedMatchIsHome);
                                liveBallMarker.style.left = Length.Percent(ballPosition.x * 100f);
                                liveBallMarker.style.top = Length.Percent(ballPosition.y * 100f);
                            }
                        }
                        if (data.MatchHomeName != displayedHomeName ||
                            data.MatchAwayName != displayedAwayName)
                        {
                            // A world week can contain a league tie followed by a cup
                            // or European tie. Rebuild the live board for the next fixture.
                            navigate(TactiqonScreen.Matches);
                            return;
                        }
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
                            MatchEvent latestEvent = data.MatchPlaybackEvents.LastOrDefault();
                            commentaryLabel.text = latestEvent == null
                                ? "Komentář čeká na první událost."
                                : latestEvent.Minute + "'  •  " + latestEvent.Description;
                            timeline.Clear();
                            timeline.Add(TactiqonUiTheme.Heading("Časová osa utkání", 17));
                            foreach (MatchEvent item in data.MatchPlaybackEvents.Reverse().Take(10))
                            {
                                AddMatchTimelineEvent(timeline, item);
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
            navigation.Add(TactiqonUiTheme.ActionButton("Předzápasová taktika", () => navigate(TactiqonScreen.Squad)));
            navigation.Add(TactiqonUiTheme.ActionButton("Ligová tabulka", () => navigate(TactiqonScreen.Competitions)));
            navigation.Add(TactiqonUiTheme.ActionButton("Statistiky hráčů", () => navigate(TactiqonScreen.Statistics)));
            page.Add(navigation);
        }

        private static void AddMatchTimelineEvent(VisualElement timeline, MatchEvent item)
        {
            var eventRow = TactiqonUiTheme.Row();
            eventRow.style.alignItems = Align.FlexStart;
            eventRow.style.paddingTop = 8;
            eventRow.style.paddingBottom = 8;
            eventRow.style.borderBottomWidth = 1;
            eventRow.style.borderBottomColor = TactiqonUiTheme.Border;
            var minute = new Label(item.Minute + "'");
            minute.style.minWidth = 34;
            minute.style.color = TactiqonUiTheme.Orange;
            minute.style.unityFontStyleAndWeight = UnityEngine.FontStyle.Bold;

            var marker = new Label(MatchEventMarker(item.Type));
            marker.style.minWidth = 72;
            marker.style.unityFontStyleAndWeight = UnityEngine.FontStyle.Bold;
            marker.style.fontSize = 12;
            marker.style.color = MatchEventColor(item.Type);

            var description = new Label(item.Description);
            description.style.flexGrow = 1;
            description.style.minWidth = 0;
            description.style.whiteSpace = WhiteSpace.Normal;
            description.style.color = TactiqonUiTheme.Text;
            eventRow.Add(minute);
            eventRow.Add(marker);
            eventRow.Add(description);
            timeline.Add(eventRow);
        }

        private static string MatchEventMarker(MatchEventType type)
        {
            switch (type)
            {
                case MatchEventType.Goal: return "GÓL";
                case MatchEventType.YellowCard: return "ŽLUTÁ KARTA";
                case MatchEventType.RedCard: return "ČERVENÁ KARTA";
                case MatchEventType.Substitution: return "STŘÍDÁNÍ";
                case MatchEventType.Shot: return "STŘELA";
                case MatchEventType.Save: return "ZÁKROK";
                case MatchEventType.Corner: return "ROH";
                case MatchEventType.HalfTime: return "POLOČAS";
                case MatchEventType.FullTime: return "KONEC";
                case MatchEventType.Foul: return "FAUL";
                case MatchEventType.TacticalChange: return "TAKTIKA";
                case MatchEventType.KeyPass: return "KLÍČ. PŘIHRÁVKA";
                case MatchEventType.Tackle: return "ODEBRÁNÍ";
                default: return "UDÁLOST";
            }
        }

        private static Color MatchEventColor(MatchEventType type)
        {
            switch (type)
            {
                case MatchEventType.Goal: return TactiqonUiTheme.Green;
                case MatchEventType.RedCard: return TactiqonUiTheme.Red;
                case MatchEventType.YellowCard: return TactiqonUiTheme.Yellow;
                case MatchEventType.Substitution:
                case MatchEventType.TacticalChange:
                case MatchEventType.InstructionChange: return TactiqonUiTheme.Blue;
                default: return TactiqonUiTheme.Muted;
            }
        }

        private static float PassingAccuracy(MatchTeamStatistics statistics)
        {
            return statistics == null || statistics.PassesAttempted <= 0 ? 0f :
                (float)statistics.PassesCompleted * 100f / statistics.PassesAttempted;
        }

        private static VisualElement CreateLiveMatchPlayerCard(
            MatchPlayerPerformance performance, bool onPitch,
            Action<string, string> onDrop, Action<string> onSelect = null)
        {
            Player player = performance.Player;
            Color tierColor = PlayerCardTierColor(player.OverallRating);
            Color tierBackground = PlayerCardTierBackground(player.OverallRating);
            var card = new VisualElement();
            card.pickingMode = PickingMode.Position;
            card.AddToClassList("tactiqon-player-card");
            card.AddToClassList(onPitch
                ? "tactiqon-live-pitch-player" : "tactiqon-live-bench-player");
            card.userData = player.Id;
            if (onSelect != null)
                card.RegisterCallback<ClickEvent>(_ => onSelect(player.Id));
            card.style.flexDirection = FlexDirection.Column;
            card.style.alignItems = Align.Stretch;
            card.style.justifyContent = Justify.FlexStart;
            card.style.paddingLeft = 6;
            card.style.paddingRight = 6;
            card.style.paddingTop = 6;
            card.style.paddingBottom = 6;
            card.style.minHeight = 82;
            card.style.backgroundColor = tierBackground;
            card.style.borderTopWidth = 2;
            card.style.borderBottomWidth = 2;
            card.style.borderLeftWidth = 2;
            card.style.borderRightWidth = 2;
            card.style.borderTopColor = tierColor;
            card.style.borderBottomColor = tierColor;
            card.style.borderLeftColor = tierColor;
            card.style.borderRightColor = tierColor;
            card.style.borderTopLeftRadius = 11;
            card.style.borderTopRightRadius = 11;
            card.style.borderBottomLeftRadius = 11;
            card.style.borderBottomRightRadius = 11;

            var top = new VisualElement();
            top.style.flexDirection = FlexDirection.Row;
            top.style.justifyContent = Justify.SpaceBetween;
            top.style.alignItems = Align.Center;
            var ratingBadge = new VisualElement();
            ratingBadge.style.backgroundColor = tierColor;
            ratingBadge.style.paddingLeft = 6;
            ratingBadge.style.paddingRight = 6;
            ratingBadge.style.paddingTop = 2;
            ratingBadge.style.paddingBottom = 2;
            ratingBadge.style.borderTopLeftRadius = 6;
            ratingBadge.style.borderTopRightRadius = 6;
            ratingBadge.style.borderBottomLeftRadius = 6;
            ratingBadge.style.borderBottomRightRadius = 6;
            var overall = new Label(player.OverallRating.ToString());
            overall.style.color = new Color(0.08f, 0.09f, 0.10f, 1f);
            overall.style.fontSize = 16;
            overall.style.unityFontStyleAndWeight = FontStyle.Bold;
            ratingBadge.Add(overall);
            top.Add(ratingBadge);
            var rarity = new Label(PlayerCardTierName(player.OverallRating));
            rarity.style.color = tierColor;
            rarity.style.fontSize = 8;
            rarity.style.unityFontStyleAndWeight = FontStyle.Bold;
            rarity.style.flexGrow = 1;
            rarity.style.unityTextAlign = TextAnchor.MiddleCenter;
            top.Add(rarity);
            var matchRating = new Label(performance.MinutesPlayed <= 0
                ? "—" : performance.Rating.ToString("0.0"));
            matchRating.AddToClassList("tactiqon-live-match-rating");
            Color matchRatingColor = performance.MinutesPlayed <= 0
                ? TactiqonUiTheme.Muted
                : performance.Rating >= 7.0m ? TactiqonUiTheme.Green
                : performance.Rating >= 6.0m ? TactiqonUiTheme.Yellow
                : TactiqonUiTheme.Red;
            matchRating.style.color = matchRatingColor;
            matchRating.style.fontSize = 14;
            matchRating.style.unityFontStyleAndWeight = FontStyle.Bold;
            matchRating.style.backgroundColor = new Color(matchRatingColor.r * 0.20f,
                matchRatingColor.g * 0.20f, matchRatingColor.b * 0.20f, 1f);
            matchRating.style.paddingLeft = 5;
            matchRating.style.paddingRight = 5;
            matchRating.style.borderTopLeftRadius = 6;
            matchRating.style.borderTopRightRadius = 6;
            matchRating.style.borderBottomLeftRadius = 6;
            matchRating.style.borderBottomRightRadius = 6;
            top.Add(matchRating);
            card.Add(top);

            var name = new Label(TacticalPlayerName(player.FullName));
            name.style.color = TactiqonUiTheme.Text;
            name.style.fontSize = 12;
            name.style.unityFontStyleAndWeight = FontStyle.Bold;
            name.style.unityTextAlign = TextAnchor.MiddleCenter;
            name.style.whiteSpace = WhiteSpace.Normal;
            name.style.maxHeight = 28;
            card.Add(name);

            var detail = new Label(onPitch
                ? TacticalPositionName(PositionName(player.PrimaryPosition)) + " • " + performance.MinutesPlayed + "'"
                : TacticalPositionName(PositionName(player.PrimaryPosition)) + " • " + player.Condition.Fitness + "%");
            detail.AddToClassList("tactiqon-live-match-detail");
            detail.style.color = TactiqonUiTheme.Muted;
            detail.style.fontSize = 9;
            detail.style.unityTextAlign = TextAnchor.MiddleCenter;
            card.Add(detail);

            var contribution = new Label(performance.Goals + " G  •  " + performance.Assists + " A");
            contribution.AddToClassList("tactiqon-live-match-contribution");
            contribution.style.color = TactiqonUiTheme.Orange;
            contribution.style.fontSize = 9;
            contribution.style.unityFontStyleAndWeight = FontStyle.Bold;
            contribution.style.unityTextAlign = TextAnchor.MiddleCenter;
            contribution.style.display = performance.Goals > 0 || performance.Assists > 0
                ? DisplayStyle.Flex : DisplayStyle.None;
            card.Add(contribution);

            if (!onPitch && onDrop != null)
            {
                // Drag gesture order is incoming bench player -> outgoing pitch player.
                // The caller converts that pair to the controller's parameter order.
                EnableTacticalDrag(card, player.Id, null,
                    (incomingId, outgoingId) => onDrop(incomingId, outgoingId));
            }
            return card;
        }

        private static void AddLiveMatchSquadRow(VisualElement parent,
            MatchPlayerPerformance performance, string status)
        {
            Player player = performance.Player;
            var row = TactiqonUiTheme.Row();
            row.style.alignItems = Align.Center;
            row.style.justifyContent = Justify.SpaceBetween;
            row.style.minHeight = 66;
            row.style.paddingTop = 7;
            row.style.paddingBottom = 7;
            row.style.marginBottom = 5;
            row.style.borderBottomWidth = 1;
            row.style.borderBottomColor = TactiqonUiTheme.Border;

            var identity = new VisualElement();
            identity.style.flexGrow = 1;
            identity.style.minWidth = 0;
            var name = new Label(player.FullName);
            name.style.color = TactiqonUiTheme.Text;
            name.style.unityFontStyleAndWeight = UnityEngine.FontStyle.Bold;
            name.style.whiteSpace = WhiteSpace.Normal;
            identity.Add(name);
            var detail = TactiqonUiTheme.MutedLabel(
                PositionName(player.PrimaryPosition) + " • OVR " + player.OverallRating +
                " • kondice " + player.Condition.Fitness + " % • " +
                performance.MinutesPlayed + " min");
            detail.style.whiteSpace = WhiteSpace.Normal;
            identity.Add(detail);
            row.Add(identity);

            var score = new VisualElement();
            score.style.minWidth = 58;
            score.style.alignItems = Align.FlexEnd;
            var rating = new Label(performance.MinutesPlayed <= 0
                ? "—" : performance.Rating.ToString("0.0"));
            rating.style.fontSize = 18;
            rating.style.unityFontStyleAndWeight = UnityEngine.FontStyle.Bold;
            rating.style.color = performance.MinutesPlayed <= 0
                ? TactiqonUiTheme.Muted
                : performance.Rating >= 7.0m ? TactiqonUiTheme.Green
                : performance.Rating >= 6.0m ? TactiqonUiTheme.Yellow
                : TactiqonUiTheme.Red;
            score.Add(rating);
            var state = TactiqonUiTheme.MutedLabel(status);
            state.style.fontSize = 10;
            score.Add(state);
            row.Add(score);
            parent.Add(row);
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

        private static void BuildAcademy(VisualElement page, ITactiqonUiDataSource data,
            Action<TactiqonScreen> navigate)
        {
            page.Add(TactiqonUiTheme.Heading("Akademie", 25));
            int total = data.U19Players.Count + data.U15Players.Count;
            page.Add(TactiqonUiTheme.MutedLabel(data.ClubName + " • " + total + " mladých hráčů"));

            var overview = Card(true);
            overview.Add(TactiqonUiTheme.Heading("Rozvoj mladých hráčů", 18));
            overview.Add(TactiqonUiTheme.MutedLabel("Sleduj věk, aktuální úroveň a odhadovaný potenciál hráčů v obou věkových kategoriích."));
            var metrics = TactiqonUiTheme.Row();
            metrics.Add(Metric(data.U19Players.Count.ToString(), "Kategorie U19"));
            metrics.Add(Metric(data.U15Players.Count.ToString(), "Kategorie U15"));
            metrics.Add(Metric(data.BTeamPlayers.Count.ToString(), "B-tým"));
            overview.Add(metrics);
            overview.Add(TactiqonUiTheme.MutedLabel(data.HasBTeam
                ? "B-tým slouží jako mezistupeň mezi akademií a áčkem. Při povýšení z U19 dostane přednost, pokud má volné místo."
                : "Klub nemá aktivní B-tým. Hráči U19 mohou při splnění věkových a kapacitních podmínek přejít přímo do áčka."));
            page.Add(overview);

            if (data.HasBTeam)
                AddOptionalTeamMatchCard(page, "B-tým", data.NextBTeamMatchLabel,
                    data.HasNextBTeamMatch, data.PlayNextBTeamMatch, navigate);
            AddOptionalTeamMatchCard(page, "U19", data.NextU19MatchLabel,
                data.HasNextU19Match, data.PlayNextU19Match, navigate);
            AddOptionalTeamMatchCard(page, "U15", data.NextU15MatchLabel,
                data.HasNextU15Match, data.PlayNextU15Match, navigate);

            ClubSeasonReport lastSeason = data.LastClubSeasonReport;
            if (lastSeason != null)
            {
                var review = Card(true);
                review.Add(TactiqonUiTheme.Heading("Poslední sezonní zpráva klubu", 18));
                var reviewMetrics = TactiqonUiTheme.Row();
                reviewMetrics.Add(Metric(lastSeason.PlayersDeveloped.ToString(), "Rozvíjení hráči klubu"));
                reviewMetrics.Add(Metric(lastSeason.PlayersPromoted.ToString(), "Povýšení z akademie"));
                reviewMetrics.Add(Metric(lastSeason.PlayersReleased.ToString(), "Uvolnění z akademie"));
                reviewMetrics.Add(Metric(lastSeason.NewAcademyPlayers.Count.ToString(), "Noví hráči"));
                review.Add(reviewMetrics);
                review.Add(TactiqonUiTheme.MutedLabel(
                    "Přehled skutečně provedeného rozvoje a pohybů v posledním uzavřeném ročníku."));

                if (lastSeason.NewAcademyPlayers.Count > 0)
                {
                    review.Add(TactiqonUiTheme.Heading("Nově příchozí hráči", 15));
                    foreach (Player newcomer in lastSeason.NewAcademyPlayers
                        .OrderBy(player => player.Age).ThenBy(player => player.FullName, StringComparer.Ordinal))
                    {
                        review.Add(TactiqonUiTheme.MutedLabel(
                            newcomer.FullName + " • " + newcomer.Age + " let • " +
                            PositionName(newcomer.PrimaryPosition) + " • " +
                            (newcomer.Age <= 15 ? "U15" : "U19") + " • OVR " +
                            Overall(newcomer) + " → " + newcomer.PotentialOverallRating));
                    }
                }
                page.Add(review);
            }

            if (total == 0)
            {
                var empty = Card();
                empty.Add(TactiqonUiTheme.Heading("Akademie zatím nemá hráče", 17));
                empty.Add(TactiqonUiTheme.MutedLabel("Mládežnické soupisky se naplní při vytvoření a postupu akademických ročníků. Jakmile budou hráči zaregistrováni, objeví se zde jejich profily."));
                page.Add(empty);
                return;
            }

            AddAcademyGroup(page, "U19", data.U19Players, data, navigate);
            AddAcademyGroup(page, "U15", data.U15Players, data, navigate);
        }

        private static void AddOptionalTeamMatchCard(VisualElement page,
            string teamName, string matchLabel, bool hasFixture, Action play,
            Action<TactiqonScreen> navigate)
        {
            var card = Card();
            card.Add(TactiqonUiTheme.Heading(teamName + " • soutěžní zápasy", 17));
            card.Add(TactiqonUiTheme.MutedLabel(hasFixture
                ? matchLabel + " • živý zápas můžeš odehrát dobrovolně."
                : "V aktuálním kalendářním týdnu není naplánovaný další zápas."));
            if (hasFixture)
                card.Add(TactiqonUiTheme.ActionButton("Odehrát živě", () =>
                {
                    play();
                    navigate(TactiqonScreen.Matches);
                }, true));
            else
                card.Add(TactiqonUiTheme.MutedLabel("Při zpracování kalendáře se zápas odehraje automatickou simulací."));
            page.Add(card);
        }

        private static void AddAcademyGroup(VisualElement page, string title,
            IReadOnlyList<Player> players, ITactiqonUiDataSource data,
            Action<TactiqonScreen> navigate)
        {
            var card = Card();
            card.Add(TactiqonUiTheme.Heading(title + " • " + players.Count + " hráčů", 17));
            if (players.Count == 0)
            {
                card.Add(TactiqonUiTheme.MutedLabel("V této kategorii zatím nejsou žádní registrovaní hráči."));
                page.Add(card);
                return;
            }

            foreach (Player player in players
                .OrderByDescending(player => player.PotentialOverallRating)
                .ThenByDescending(Overall))
            {
                var row = TactiqonUiTheme.Row();
                row.style.alignItems = Align.Stretch;
                row.style.backgroundColor = TactiqonUiTheme.SurfaceRaised;
                row.style.borderTopLeftRadius = 11;
                row.style.borderTopRightRadius = 11;
                row.style.borderBottomLeftRadius = 11;
                row.style.borderBottomRightRadius = 11;
                row.style.paddingLeft = 10;
                row.style.paddingRight = 10;
                row.style.paddingTop = 10;
                row.style.paddingBottom = 10;
                row.style.marginBottom = 8;
                var details = new VisualElement();
                details.style.flexGrow = 1;
                details.style.minWidth = 0;
                var name = new Label(player.FullName);
                name.style.color = TactiqonUiTheme.Text;
                name.style.unityFontStyleAndWeight = UnityEngine.FontStyle.Bold;
                details.Add(name);
                details.Add(TactiqonUiTheme.MutedLabel(player.Age + " let • " +
                    PositionName(player.PrimaryPosition) + " • OVR " + Overall(player) +
                    " → " + player.PotentialOverallRating + " potenciál OVR • " +
                    "tempo rozvoje " + player.DevelopmentProfile.DevelopmentRate));
                details.Add(TactiqonUiTheme.MutedLabel(
                    "Příspěvek trenéra mládeže k tréninku: +" +
                    data.GetYouthCoachBonus(player.Id)));
                row.Add(details);
                var actions = TactiqonUiTheme.Row();
                actions.style.width = Length.Percent(100);
                var profileButton = TactiqonUiTheme.ActionButton("Profil", () =>
                {
                    data.SelectPlayer(player.Id);
                    navigate(TactiqonScreen.PlayerDetail);
                });
                profileButton.style.flexGrow = 1;
                profileButton.style.minWidth = 112;
                actions.Add(profileButton);

                bool canPromote = data.CanPromoteAcademyPlayer(player.Id);
                var promoteButton = TactiqonUiTheme.ActionButton(
                    data.GetAcademyPromotionLabel(player.Id), () =>
                    {
                        if (data.PromoteAcademyPlayer(player.Id))
                            navigate(TactiqonScreen.Academy);
                    });
                promoteButton.SetEnabled(canPromote);
                promoteButton.style.flexGrow = 1;
                promoteButton.style.minWidth = 132;
                actions.Add(promoteButton);
                row.Add(actions);
                card.Add(row);
            }
            page.Add(card);
        }

        private static void BuildTransfers(VisualElement page, ITactiqonUiDataSource data,
            Action<TactiqonScreen> navigate)
        {
            page.Add(TactiqonUiTheme.Heading("Přestupový trh", 25));
            page.Add(TactiqonUiTheme.MutedLabel("Hráči z celého světa, volní hráči a odeslané nabídky"));

            long committedTransferFees = data.TransferOffers
                .Where(offer => offer.BuyingClubId == data.ClubId &&
                    (offer.Status == TransferOfferStatus.Pending ||
                     offer.Status == TransferOfferStatus.Accepted))
                .Sum(offer => offer.Fee);
            long availableTransferBudget = Math.Max(0, data.TransferBudget - committedTransferFees);
            long availableWeeklyWageBudget = data.WeeklyWageBudget -
                data.WeeklyWageTotal - data.CommittedIncomingWeeklyWages;

            var overview = Card(true);
            overview.Add(TactiqonUiTheme.Heading("Přestupové okno", 18));
            overview.Add(TactiqonUiTheme.MutedLabel(data.TransferWindowStatus));
            var metrics = TactiqonUiTheme.Row();
            metrics.style.flexWrap = Wrap.Wrap;
            metrics.Add(Metric((data.TransferBudget / 1000000m).ToString("0.0") + " mil. €", "Přestupový rozpočet"));
            metrics.Add(Metric((committedTransferFees / 1000000m).ToString("0.0") + " mil. €", "Rezervováno v nabídkách"));
            metrics.Add(Metric((availableTransferBudget / 1000000m).ToString("0.0") + " mil. €", "Volný rozpočet"));
            metrics.Add(Metric((data.CommittedIncomingWeeklyWages / 1000m).ToString("0.0") + " tis. €",
                "Rezervované mzdy / týden"));
            metrics.Add(Metric((Math.Max(0, availableWeeklyWageBudget) / 1000m).ToString("0.0") + " tis. €",
                "Volný mzdový prostor"));
            metrics.Add(Metric(data.FreeAgents.Count.ToString(), "Volní hráči"));
            metrics.Add(Metric(data.TransferOffers.Count.ToString(), "Přestupové nabídky"));
            overview.Add(metrics);
            overview.Add(TactiqonUiTheme.ActionButton("Moje soupiska", () => navigate(TactiqonScreen.Tactics)));
            page.Add(overview);

            if (!data.IsTransferWindowOpen)
            {
                var closed = Card();
                closed.Add(TactiqonUiTheme.MutedLabel("Nabídky a podpisy hráčů jsou dostupné pouze během přestupového okna. Trh můžeš procházet i mimo něj."));
                page.Add(closed);
            }

            var searchCard = Card();
            searchCard.Add(TactiqonUiTheme.Heading("Vyhledat hráče", 18));
            var search = new TextField("Jméno nebo pozice");
            TactiqonUiTheme.StyleInput(search);
            search.style.marginTop = 6;
            search.style.width = Length.Percent(100);
            search.style.minHeight = 54;
            searchCard.Add(search);
            var marketFilters = TactiqonUiTheme.Row();
            marketFilters.style.flexWrap = Wrap.Wrap;
            var positionChoices = new List<string> { "Všechny pozice" };
            positionChoices.AddRange(data.TransferTargets.Concat(data.FreeAgents)
                .Select(player => PositionName(player.PrimaryPosition))
                .Distinct().OrderBy(position => position, StringComparer.Ordinal));
            var positionFilter = new DropdownField("Pozice", positionChoices, 0);
            var overallChoices = new List<string> { "Všichni", "60+", "70+", "80+", "90+" };
            var overallFilter = new DropdownField("Minimální OVR", overallChoices, 0);
            var ageFilter = new DropdownField("Věk", new List<string>
                { "Všichni", "Do 21 let", "22–27 let", "28+ let" }, 0);
            var potentialFilter = new DropdownField("Minimální potenciál", new List<string>
                { "Všichni", "70+", "80+", "90+" }, 0);
            foreach (VisualElement filter in new VisualElement[]
                { positionFilter, overallFilter, ageFilter, potentialFilter })
            {
                TactiqonUiTheme.StyleInput(filter);
                filter.style.flexGrow = 1;
                filter.style.flexBasis = 0;
                filter.style.minWidth = 130;
                filter.style.minHeight = 50;
            }
            marketFilters.Add(positionFilter);
            marketFilters.Add(overallFilter);
            marketFilters.Add(ageFilter);
            marketFilters.Add(potentialFilter);
            searchCard.Add(marketFilters);
            page.Add(searchCard);

            var contractedSection = Card();
            contractedSection.Add(TactiqonUiTheme.Heading("Hráči pod smlouvou", 17));
            var contractedResults = new VisualElement();
            contractedSection.Add(contractedResults);
            page.Add(contractedSection);

            var freeSection = Card();
            freeSection.Add(TactiqonUiTheme.Heading("Volní hráči", 17));
            var freeResults = new VisualElement();
            freeSection.Add(freeResults);
            page.Add(freeSection);

            var offersCard = Card();
            offersCard.Add(TactiqonUiTheme.Heading("Přestupové nabídky", 17));
            if (data.TransferOffers.Count == 0)
                offersCard.Add(TactiqonUiTheme.MutedLabel("Zatím nemáš žádné příchozí ani odchozí nabídky."));
            else
                foreach (TransferOffer offer in data.TransferOffers.OrderByDescending(item => item.OfferDate))
                {
                    var row = TactiqonUiTheme.Row();
                    row.style.alignItems = Align.Stretch;
                    row.style.paddingTop = 8;
                    row.style.paddingBottom = 8;
                    var details = new VisualElement();
                    details.style.flexGrow = 1;
                    details.style.minWidth = 150;
                    string playerName = data.GetPlayerName(offer.PlayerId);
                    details.Add(TactiqonUiTheme.Heading(playerName + " • " + offer.Fee.ToString("N0") + " €", 14));
                    string direction = offer.SellingClubId == data.ClubId
                        ? "Nabídka od " + data.GetClubName(offer.BuyingClubId)
                        : "Nabídka pro " + data.GetClubName(offer.SellingClubId);
                    details.Add(TactiqonUiTheme.MutedLabel(direction +
                        " • Stav: " + OfferStatusName(offer.Status) +
                        " • " + offer.OfferDate.ToString("dd.MM.yyyy")));
                    if (offer.Status == TransferOfferStatus.Pending)
                    {
                        details.Add(TactiqonUiTheme.MutedLabel(
                            "Lhůta pro odpověď: " + offer.OfferDate.AddDays(7).ToString("dd.MM.yyyy")));
                    }
                    else if (offer.Status == TransferOfferStatus.Accepted &&
                        offer.BuyingClubId == data.ClubId)
                    {
                        details.Add(TactiqonUiTheme.StatusChip(
                            "Čeká na dokončení přestupu", TactiqonUiTheme.Green));
                    }
                    row.Add(details);
                    if (offer.SellingClubId == data.ClubId &&
                        offer.Status == TransferOfferStatus.Pending)
                    {
                        var accept = TactiqonUiTheme.ActionButton("Přijmout", () =>
                        {
                            if (data.RespondToTransferOffer(offer.Id, true))
                                navigate(TactiqonScreen.Transfers);
                        });
                        var reject = TactiqonUiTheme.ActionButton("Odmítnout", () =>
                        {
                            if (data.RespondToTransferOffer(offer.Id, false))
                                navigate(TactiqonScreen.Transfers);
                        });
                        row.Add(accept);
                        row.Add(reject);
                    }
                    if (offer.BuyingClubId == data.ClubId &&
                        offer.Status == TransferOfferStatus.Accepted)
                    {
                        var complete = TactiqonUiTheme.ActionButton("Dokončit přestup", () =>
                        {
                            try
                            {
                                if (data.CompleteAcceptedTransfer(offer.Id)) navigate(TactiqonScreen.Transfers);
                            }
                            catch (InvalidOperationException exception)
                            {
                                details.Add(TactiqonUiTheme.MutedLabel(exception.Message));
                            }
                        });
                        complete.SetEnabled(true);
                        row.Add(complete);
                    }
                    offersCard.Add(row);
                }
            page.Add(offersCard);

            var loansCard = Card();
            loansCard.Add(TactiqonUiTheme.Heading("Hostování", 18));
            loansCard.Add(TactiqonUiTheme.MutedLabel(
                "Pošli hráče na hostování do jiného klubu. Hostující klub přebírá jeho týdenní mzdu."));
            if (data.LoanCandidates.Count == 0)
            {
                loansCard.Add(TactiqonUiTheme.MutedLabel(
                    "Momentálně nemáš žádného hráče A-týmu nebo B-týmu vhodného k hostování."));
            }
            else if (data.LoanDestinations.Count == 0)
            {
                loansCard.Add(TactiqonUiTheme.MutedLabel("Není dostupný žádný jiný klub."));
            }
            else
            {
                var loanPlayerChoices = data.LoanCandidates
                    .Select(player => player.FullName + " • " + player.Age + " let • OVR " + Overall(player))
                    .ToList();
                var loanClubChoices = data.LoanDestinations.Select(club => club.Name).ToList();
                var loanPlayer = new DropdownField("Hráč", loanPlayerChoices, 0);
                var loanClub = new DropdownField("Klub", loanClubChoices, 0);
                var loanDuration = new DropdownField("Délka hostování",
                    new System.Collections.Generic.List<string> { "90 dní", "180 dní", "365 dní" }, 1);
                var loanFee = new IntegerField("Poplatek za hostování (€)") { value = 0 };
                foreach (VisualElement field in new VisualElement[] { loanPlayer, loanClub, loanDuration, loanFee })
                {
                    field.style.width = Length.Percent(100);
                    field.style.minHeight = 54;
                    field.style.marginBottom = 7;
                }
                loansCard.Add(loanPlayer);
                loansCard.Add(loanClub);
                loansCard.Add(loanDuration);
                loansCard.Add(loanFee);
                var arrangeLoan = TactiqonUiTheme.ActionButton("Odeslat na hostování", () =>
                {
                    if (!data.IsTransferWindowOpen)
                    {
                        loansCard.Add(TactiqonUiTheme.MutedLabel(
                            "Hostování lze sjednat pouze během přestupového okna."));
                        return;
                    }
                    int playerIndex = Math.Max(0, loanPlayer.index);
                    int clubIndex = Math.Max(0, loanClub.index);
                    int[] durations = { 90, 180, 365 };
                    try
                    {
                        if (data.ArrangePlayerLoan(data.LoanCandidates[playerIndex].Id,
                            data.LoanDestinations[clubIndex].Id, durations[Math.Max(0,
                                Math.Min(durations.Length - 1, loanDuration.index))], loanFee.value))
                            navigate(TactiqonScreen.Transfers);
                    }
                    catch (InvalidOperationException exception)
                    {
                        loansCard.Add(TactiqonUiTheme.MutedLabel(exception.Message));
                    }
                    catch (ArgumentException exception)
                    {
                        loansCard.Add(TactiqonUiTheme.MutedLabel(exception.Message));
                    }
                }, true);
                arrangeLoan.SetEnabled(data.IsTransferWindowOpen);
                loansCard.Add(arrangeLoan);
            }

            foreach (LoanAgreement loan in data.LoanAgreements)
            {
                var loanRow = TactiqonUiTheme.Row();
                loanRow.style.alignItems = Align.Stretch;
                loanRow.style.paddingTop = 8;
                loanRow.style.paddingBottom = 8;
                var loanDetails = new VisualElement();
                loanDetails.style.flexGrow = 1;
                loanDetails.style.minWidth = 150;
                loanDetails.Add(TactiqonUiTheme.Heading(data.GetPlayerName(loan.PlayerId), 14));
                loanDetails.Add(TactiqonUiTheme.MutedLabel(
                    "Klub: " + data.GetClubName(loan.ParentClubId) + " → " +
                    data.GetClubName(loan.BorrowingClubId) +
                    " • do " + loan.EndDate.ToString("dd.MM.yyyy") +
                    " • " + (loan.Status == LoanAgreementStatus.Active ? "Aktivní" : "Vrácený")));
                loanRow.Add(loanDetails);
                if (loan.Status == LoanAgreementStatus.Active && loan.ParentClubId == data.ClubId)
                {
                    var extend30 = TactiqonUiTheme.ActionButton("+30 dní", () =>
                    {
                        try
                        {
                            if (data.ExtendPlayerLoan(loan.Id, 30)) navigate(TactiqonScreen.Transfers);
                        }
                        catch (Exception exception) when (exception is InvalidOperationException || exception is ArgumentException)
                        {
                            loansCard.Add(TactiqonUiTheme.MutedLabel(exception.Message));
                        }
                    });
                    extend30.SetEnabled(data.CanExtendPlayerLoan(loan.Id, 30));
                    loanRow.Add(extend30);

                    var extend60 = TactiqonUiTheme.ActionButton("+60 dní", () =>
                    {
                        try
                        {
                            if (data.ExtendPlayerLoan(loan.Id, 60)) navigate(TactiqonScreen.Transfers);
                        }
                        catch (Exception exception) when (exception is InvalidOperationException || exception is ArgumentException)
                        {
                            loansCard.Add(TactiqonUiTheme.MutedLabel(exception.Message));
                        }
                    });
                    extend60.SetEnabled(data.CanExtendPlayerLoan(loan.Id, 60));
                    loanRow.Add(extend60);

                    var recall = TactiqonUiTheme.ActionButton("Stáhnout z hostování", () =>
                    {
                        try
                        {
                            if (data.RecallPlayerLoan(loan.Id)) navigate(TactiqonScreen.Transfers);
                        }
                        catch (InvalidOperationException exception)
                        {
                            loansCard.Add(TactiqonUiTheme.MutedLabel(exception.Message));
                        }
                    });
                    recall.SetEnabled(data.CanRecallPlayerLoan(loan.Id));
                    loanRow.Add(recall);
                }
                loansCard.Add(loanRow);
            }
            page.Add(loansCard);

            // Sort the large global market lists once per screen build, not on
            // every character typed into the search field.
            IReadOnlyList<Player> orderedContractedPlayers = data.TransferTargets
                .OrderByDescending(Overall).ThenBy(player => player.Age)
                .ToList().AsReadOnly();
            IReadOnlyList<Player> orderedFreeAgents = data.FreeAgents
                .OrderByDescending(Overall).ThenBy(player => player.Age)
                .ToList().AsReadOnly();
            Action render = () =>
            {
                string query = search.value ?? string.Empty;
                string position = positionFilter.index <= 0
                    ? null : positionFilter.value;
                int[] minimumRatings = { 0, 60, 70, 80, 90 };
                int minimumOverall = minimumRatings[Math.Max(0,
                    Math.Min(minimumRatings.Length - 1, overallFilter.index))];
                int[] minimumPotentials = { 0, 70, 80, 90 };
                int minimumPotential = minimumPotentials[Math.Max(0,
                    Math.Min(minimumPotentials.Length - 1, potentialFilter.index))];
                int ageRange = Math.Max(0, Math.Min(3, ageFilter.index));
                RenderTransferPlayerList(contractedResults, orderedContractedPlayers,
                    query, position, minimumOverall, ageRange, minimumPotential, data, false,
                    availableTransferBudget, availableWeeklyWageBudget, navigate);
                RenderTransferPlayerList(freeResults, orderedFreeAgents,
                    query, position, minimumOverall, ageRange, minimumPotential, data, true,
                    availableTransferBudget, availableWeeklyWageBudget, navigate);
            };
            search.RegisterValueChangedCallback(_ => render());
            positionFilter.RegisterValueChangedCallback(_ => render());
            overallFilter.RegisterValueChangedCallback(_ => render());
            ageFilter.RegisterValueChangedCallback(_ => render());
            potentialFilter.RegisterValueChangedCallback(_ => render());
            render();
        }

        private static void RenderTransferPlayerList(VisualElement container, IReadOnlyList<Player> players,
            string query, string selectedPosition, int minimumOverall, int ageRange,
            int minimumPotential, ITactiqonUiDataSource data, bool freeAgent,
            long availableTransferBudget, long availableWeeklyWageBudget, Action<TactiqonScreen> navigate)
        {
            container.Clear();
            IEnumerable<Player> filtered = players.Where(player =>
                (string.IsNullOrWhiteSpace(query) ||
                 player.FullName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                 player.PrimaryPosition.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) &&
                (string.IsNullOrWhiteSpace(selectedPosition) ||
                 PositionName(player.PrimaryPosition) == selectedPosition) &&
                player.OverallRating >= minimumOverall &&
                (ageRange == 0 || (ageRange == 1 && player.Age <= 21) ||
                    (ageRange == 2 && player.Age >= 22 && player.Age <= 27) ||
                    (ageRange == 3 && player.Age >= 28)) &&
                player.PotentialOverallRating >= minimumPotential);
            // Input lists are already ranked. Filtering can stop as soon as the
            // first 31 matches are found instead of sorting thousands of players
            // again on every keystroke.
            List<Player> results = filtered.Take(31).ToList();
            bool hasMoreResults = results.Count > 30;
            if (hasMoreResults) results.RemoveAt(results.Count - 1);
            if (results.Count == 0)
            {
                container.Add(TactiqonUiTheme.MutedLabel("Žádní hráči neodpovídají hledání."));
                return;
            }

            foreach (Player player in results)
            {
                var row = TactiqonUiTheme.Row();
                row.style.flexDirection = FlexDirection.Column;
                row.style.alignItems = Align.Stretch;
                row.style.paddingTop = 9;
                row.style.paddingBottom = 9;
                var details = new VisualElement();
                details.style.flexGrow = 1;
                details.style.minWidth = 0;
                details.Add(TactiqonUiTheme.Heading(player.FullName, 15));
                string clubName = freeAgent ? "Volný hráč" : data.GetPlayerClubName(player.Id);
                long value = freeAgent ? 0 :
                    Tactiqon.Application.Transfers.TransferMarket.EstimateMarketValue(player);
                details.Add(TactiqonUiTheme.MutedLabel(PositionName(player.PrimaryPosition) +
                    " • " + player.Age + " let • " + clubName));
                details.Add(TactiqonUiTheme.StatusChip("OVR " + Overall(player),
                    PlayerCardTierColor(Overall(player))));
                details.Add(TactiqonUiTheme.MutedLabel("Potenciál OVR: " +
                    player.PotentialOverallRating));
                if (!freeAgent)
                    details.Add(TactiqonUiTheme.MutedLabel("Odhad ceny: " + value.ToString("N0") + " €"));
                details.Add(TactiqonUiTheme.MutedLabel("Týdenní mzda: " +
                    player.Contract.WeeklyWage.ToString("N0") + " €"));
                row.Add(details);

                var addOnBonus = new IntegerField("Bonus po 20 zápasech (€)") { value = 0 };
                var sellOnPercentage = new IntegerField("Podíl z dalšího prodeje (%)") { value = 0 };
                var proposedFee = new IntegerField("Nabízená přestupní částka (€)")
                {
                    value = freeAgent ? 0 : (int)Math.Min(int.MaxValue, Math.Max(0, value))
                };
                sellOnPercentage.tooltip = "Procento z příští přestupní částky, které při dalším prodeji obdrží současný prodávající klub.";
                if (!freeAgent)
                {
                    proposedFee.style.width = Length.Percent(100);
                    proposedFee.style.minHeight = 50;
                    row.Add(proposedFee);
                    var terms = TactiqonUiTheme.Row();
                    terms.style.flexWrap = Wrap.Wrap;
                    addOnBonus.style.flexGrow = 1;
                    addOnBonus.style.minWidth = 180;
                    addOnBonus.style.width = Length.Percent(100);
                    sellOnPercentage.style.flexGrow = 1;
                    sellOnPercentage.style.minWidth = 180;
                    sellOnPercentage.style.width = Length.Percent(100);
                    terms.Add(addOnBonus);
                    terms.Add(sellOnPercentage);
                    row.Add(terms);
                }

                bool canAffordWage = availableWeeklyWageBudget >= 0 &&
                    player.Contract.WeeklyWage <= availableWeeklyWageBudget;
                bool canAffordTransfer = freeAgent ||
                    (availableTransferBudget > 0 && data.ClubBalance > 0);
                bool canMakeMove = data.IsTransferWindowOpen && canAffordWage && canAffordTransfer;
                string restriction = !data.IsTransferWindowOpen ? "Přestupové okno je zavřené" :
                    !canAffordWage ? "Nedostatečný mzdový rozpočet" :
                    !canAffordTransfer ? "Nedostatek prostředků na přestup" :
                    (!freeAgent && proposedFee.value > availableTransferBudget)
                        ? "Uprav částku podle volného rozpočtu" : "Hráč je dostupný";
                Color restrictionColor = canMakeMove ? TactiqonUiTheme.Green : TactiqonUiTheme.Yellow;
                row.Add(TactiqonUiTheme.StatusChip(restriction, restrictionColor));

                var action = TactiqonUiTheme.ActionButton(freeAgent ? "Podepsat hráče" : "Předložit nabídku",
                    () =>
                    {
                        try
                        {
                            if (addOnBonus.value < 0)
                                throw new ArgumentOutOfRangeException(nameof(addOnBonus), "Bonus nemůže být záporný.");
                            if (sellOnPercentage.value < 0 || sellOnPercentage.value > 100)
                                throw new ArgumentOutOfRangeException(nameof(sellOnPercentage), "Podíl z dalšího prodeje musí být 0–100 %.");
                            if (!freeAgent && proposedFee.value <= 0)
                                throw new ArgumentOutOfRangeException(nameof(proposedFee), "Nabízená částka musí být vyšší než 0 €.");
                            if (!freeAgent && (proposedFee.value > availableTransferBudget ||
                                proposedFee.value > data.ClubBalance))
                                throw new InvalidOperationException("Nabízená částka překračuje dostupný přestupový rozpočet nebo zůstatek klubu.");
                            bool success = freeAgent
                                ? data.SignFreeAgent(player.Id)
                                : data.MakeTransferOffer(player.Id, addOnBonus.value,
                                    sellOnPercentage.value, proposedFee.value);
                            if (success) navigate(TactiqonScreen.Transfers);
                        }
                        catch (Exception exception) when (exception is InvalidOperationException ||
                            exception is ArgumentException)
                        {
                            container.Clear();
                            container.Add(TactiqonUiTheme.MutedLabel(exception.Message));
                        }
                    }, true);
                action.style.width = Length.Percent(100);
                action.SetEnabled(canMakeMove);
                row.Add(action);
                container.Add(row);
            }
            if (hasMoreResults)
                container.Add(TactiqonUiTheme.MutedLabel("Zobrazeno 30 hráčů. Upřesni hledání pro další výsledky."));
        }

        private static string OfferStatusName(TransferOfferStatus status)
        {
            switch (status)
            {
                case TransferOfferStatus.Pending: return "Čeká na odpověď";
                case TransferOfferStatus.Accepted: return "Přijata";
                case TransferOfferStatus.Rejected: return "Odmítnuta";
                case TransferOfferStatus.Completed: return "Dokončena";
                case TransferOfferStatus.Cancelled: return "Zrušena";
                default: return status.ToString();
            }
        }


        private static void BuildTraining(VisualElement page, ITactiqonUiDataSource data,
            Action<TactiqonScreen> navigate)
        {
            page.Add(TactiqonUiTheme.Heading("Tréninkové centrum", 25));
            page.Add(TactiqonUiTheme.MutedLabel(
                "Řiď dlouhodobý rozvoj všech čtyř týmových úrovní. Zaměření se projeví při sezonním rozvoji hráče."));

            var overview = Card(true);
            overview.Add(TactiqonUiTheme.Heading("Připravenost mužstva", 18));
            var allPlayers = data.FirstTeamPlayers.Concat(data.BTeamPlayers)
                .Concat(data.U19Players).Concat(data.U15Players)
                .Where(player => player != null && player.IsActive)
                .GroupBy(player => player.Id, StringComparer.Ordinal)
                .Select(group => group.First()).ToList();
            int fit = allPlayers.Count(player => player.Condition.IsMatchFit);
            int injured = allPlayers.Count(player => player.Condition.IsInjured ||
                player.Condition.IsInRehabilitation);
            int averageFitness = allPlayers.Count == 0 ? 0 :
                (int)Math.Round(allPlayers.Average(player => player.Condition.Fitness));
            int averageSharpness = allPlayers.Count == 0 ? 0 :
                (int)Math.Round(allPlayers.Average(player => player.Condition.MatchSharpness));
            var metrics = TactiqonUiTheme.Row();
            metrics.style.flexWrap = Wrap.Wrap;
            metrics.Add(Metric(allPlayers.Count.ToString(), "Hráči v klubu"));
            metrics.Add(Metric(fit.ToString(), "Připravení", TactiqonUiTheme.Green));
            metrics.Add(Metric(injured.ToString(), "Zranění / rehabilitace",
                injured > 0 ? TactiqonUiTheme.Red : TactiqonUiTheme.Green));
            metrics.Add(Metric(averageFitness + " %", "Průměrná kondice",
                TactiqonUiTheme.ConditionColor(averageFitness)));
            metrics.Add(Metric(averageSharpness + " %", "Rozehranost",
                TactiqonUiTheme.ConditionColor(averageSharpness)));
            overview.Add(metrics);
            overview.Add(TactiqonUiTheme.MutedLabel(
                "Denní zátěž se automaticky přizpůsobuje kondici, výdrži, věku a nedávným zápasům. Zranění a rehabilitace mají omezenou zátěž."));
            page.Add(overview);

            var medical = Card(true);
            medical.Add(TactiqonUiTheme.Heading("Zdravotní centrum", 18));
            medical.Add(TactiqonUiTheme.MutedLabel(
                "Přehled zranění, návratů po zranění a hráčů s nízkou kondicí."));
            List<Player> medicalPlayers = allPlayers.Where(player =>
                player.Condition.IsInjured || player.Condition.IsInRehabilitation ||
                player.Condition.Fitness < 55)
                .OrderByDescending(player => player.Condition.IsInjured)
                .ThenByDescending(player => player.Condition.IsInRehabilitation)
                .ThenBy(player => player.Condition.Fitness)
                .Take(8).ToList();
            if (medicalPlayers.Count == 0)
            {
                medical.Add(TactiqonUiTheme.StatusChip("KÁDR JE ZDRAVÝ",
                    TactiqonUiTheme.Green));
                medical.Add(TactiqonUiTheme.MutedLabel(
                    "Žádný hráč aktuálně nepotřebuje zvláštní zdravotní režim."));
            }
            else
            {
                foreach (Player player in medicalPlayers)
                {
                    var medicalRow = Card();
                    medicalRow.Add(TactiqonUiTheme.Heading(player.FullName, 15));
                    string medicalStatus = player.Condition.IsInjured
                        ? "Zranění • " + player.Condition.InjuryDaysRemaining + " dní"
                        : player.Condition.IsInRehabilitation
                            ? "Rehabilitace • " + player.Condition.ReturnToPlayDaysRemaining + " dní"
                            : "Nízká kondice • " + player.Condition.Fitness + " %";
                    medicalRow.Add(TactiqonUiTheme.StatusChip(medicalStatus,
                        player.Condition.IsInjured ? TactiqonUiTheme.Red :
                        player.Condition.IsInRehabilitation ? TactiqonUiTheme.Yellow :
                        TactiqonUiTheme.Blue));
                    var fitnessBar = new ProgressBar
                    {
                        title = "Kondice",
                        lowValue = 0,
                        highValue = 100,
                        value = player.Condition.Fitness
                    };
                    fitnessBar.style.height = 18;
                    medicalRow.Add(fitnessBar);
                    medical.Add(medicalRow);
                }
            }
            page.Add(medical);

            string[] groupNames = { "A-TÝM", "B-TÝM", "U19", "U15" };
            IReadOnlyList<Player>[] groups =
            {
                data.FirstTeamPlayers, data.BTeamPlayers, data.U19Players, data.U15Players
            };
            var groupButtons = new List<Button>();
            var groupRow = TactiqonUiTheme.Row();
            groupRow.style.flexWrap = Wrap.Wrap;
            var search = new TextField("Hledat hráče");
            search.style.width = Length.Percent(100);
            search.style.minHeight = 50;
            search.style.marginBottom = 8;
            var roster = new VisualElement();
            int selectedGroup = 0;

            Action<int> renderGroup = null;
            renderGroup = index =>
            {
                selectedGroup = Mathf.Clamp(index, 0, groupNames.Length - 1);
                StyleTacticalChoiceButtons(groupButtons, selectedGroup);
                roster.Clear();
                IReadOnlyList<Player> source = groups[selectedGroup] ?? Array.Empty<Player>();
                string query = (search.value ?? string.Empty).Trim();
                List<Player> players = source.Where(player => player != null && player.IsActive &&
                    (string.IsNullOrEmpty(query) ||
                     player.FullName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                     player.PrimaryPosition.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0))
                    .OrderByDescending(player => player.OverallRating)
                    .ThenBy(player => player.FullName, StringComparer.OrdinalIgnoreCase).ToList();

                var groupSummary = Card();
                groupSummary.Add(TactiqonUiTheme.Heading(groupNames[selectedGroup] + " • " +
                    source.Count + " hráčů", 16));
                if (players.Count > 0)
                {
                    int groupFit = players.Count(player => player.Condition.IsMatchFit);
                    int groupInjured = players.Count(player => player.Condition.IsInjured ||
                        player.Condition.IsInRehabilitation);
                    groupSummary.Add(TactiqonUiTheme.MutedLabel(
                        groupFit + " připravených • " + groupInjured +
                        " zraněných / v rehabilitaci • průměrné OVR " +
                        players.Average(player => player.OverallRating).ToString("0.0")));
                }
                else
                {
                    groupSummary.Add(TactiqonUiTheme.MutedLabel(
                        source.Count == 0 ? "V této kategorii zatím nejsou žádní hráči." :
                        "Hledání neodpovídá žádnému hráči."));
                }
                roster.Add(groupSummary);

                PlayerTrainingFocus[] focusValues =
                    (PlayerTrainingFocus[])Enum.GetValues(typeof(PlayerTrainingFocus));
                List<string> focusLabels = focusValues.Select(TrainingFocusName).ToList();
                foreach (Player player in players)
                {
                    var playerCard = Card();
                    playerCard.style.marginBottom = 8;
                    var header = TactiqonUiTheme.Row();
                    header.style.alignItems = Align.Center;
                    var identity = new VisualElement();
                    identity.style.flexGrow = 1;
                    identity.style.minWidth = 0;
                    identity.Add(TactiqonUiTheme.Heading(player.FullName, 15));
                    identity.Add(TactiqonUiTheme.MutedLabel(
                        player.Age + " let • " + PositionName(player.PrimaryPosition) +
                        " • OVR " + player.OverallRating + " • potenciál " +
                        player.PotentialOverallRating));
                    header.Add(identity);
                    header.Add(TactiqonUiTheme.StatusChip(
                        player.Condition.IsInjured ? "ZRANĚN" :
                        player.Condition.IsInRehabilitation ? "REHABILITACE" :
                        player.Condition.IsMatchFit ? "PŘIPRAVEN" : "OMEZENÁ KONDICE",
                        player.Condition.IsInjured ? TactiqonUiTheme.Red :
                        player.Condition.IsInRehabilitation ? TactiqonUiTheme.Yellow :
                        player.Condition.IsMatchFit ? TactiqonUiTheme.Green : TactiqonUiTheme.Blue));
                    playerCard.Add(header);

                    var condition = TactiqonUiTheme.Row();
                    condition.style.flexWrap = Wrap.Wrap;
                    condition.Add(Metric(player.Condition.Fitness + "%", "Kondice",
                        TactiqonUiTheme.ConditionColor(player.Condition.Fitness)));
                    condition.Add(Metric(player.Condition.MatchSharpness + "%", "Rozehranost",
                        TactiqonUiTheme.ConditionColor(player.Condition.MatchSharpness)));
                    condition.Add(Metric(player.Condition.Morale + "%", "Morálka",
                        TactiqonUiTheme.ConditionColor(player.Condition.Morale)));
                    playerCard.Add(condition);

                    playerCard.Add(TactiqonUiTheme.MutedLabel(
                        "Aktuální zaměření: " + TrainingFocusName(player.DevelopmentProfile.TrainingFocus) +
                        " • tempo rozvoje " + player.DevelopmentProfile.DevelopmentRate + " / 135" +
                        (player.Age <= 19 ? " • trenér mládeže +" +
                            data.GetYouthCoachBonus(player.Id) : string.Empty)));
                    if (data.CanManagePlayerDevelopment(player.Id))
                    {
                        var focusField = new DropdownField("Dlouhodobé zaměření",
                            focusLabels, Math.Max(0, Array.IndexOf(focusValues,
                                player.DevelopmentProfile.TrainingFocus)));
                        TactiqonUiTheme.StyleInput(focusField);
                        focusField.style.width = Length.Percent(100);
                        focusField.style.minHeight = 48;
                        focusField.RegisterValueChangedCallback(change =>
                        {
                            int focusIndex = focusLabels.IndexOf(change.newValue);
                            if (focusIndex >= 0 &&
                                data.SetPlayerTrainingFocus(player.Id, focusValues[focusIndex]))
                                navigate(TactiqonScreen.Training);
                        });
                        playerCard.Add(focusField);
                    }

                    IReadOnlyList<PlayerDevelopmentRecord> developmentHistory =
                        player.DevelopmentHistory;
                    var progressCard = Card();
                    progressCard.Add(TactiqonUiTheme.Heading("Vývoj hráče", 14));
                    if (developmentHistory.Count == 0)
                    {
                        progressCard.Add(TactiqonUiTheme.MutedLabel(
                            "Hráč zatím nemá zaznamenaný žádný dokončený sezonní rozvoj. Zvolené zaměření se vyhodnotí při sezonním přepočtu."));
                    }
                    else
                    {
                        foreach (PlayerDevelopmentRecord record in developmentHistory
                            .OrderByDescending(item => item.SeasonNumber).Take(3))
                        {
                            int overallChange = record.NewOverallRating -
                                record.PreviousOverallRating;
                            string changeLabel = overallChange > 0 ? "+" + overallChange :
                                overallChange.ToString();
                            Color changeColor = overallChange > 0 ? TactiqonUiTheme.Green :
                                overallChange < 0 ? TactiqonUiTheme.Red : TactiqonUiTheme.Blue;
                            var seasonRow = TactiqonUiTheme.Row();
                            seasonRow.style.alignItems = Align.Center;
                            var seasonDetails = new VisualElement();
                            seasonDetails.style.flexGrow = 1;
                            seasonDetails.style.minWidth = 0;
                            seasonDetails.Add(TactiqonUiTheme.Heading(
                                "Sezona " + record.SeasonNumber + " • věk " +
                                record.PreviousAge + " → " + record.NewAge, 13));
                            seasonDetails.Add(TactiqonUiTheme.MutedLabel(
                                "Zaměření: " + TrainingFocusName(record.TrainingFocus)));
                            string attributeChanges = DevelopmentAttributeChanges(record);
                            if (!string.IsNullOrWhiteSpace(attributeChanges))
                                seasonDetails.Add(TactiqonUiTheme.MutedLabel(attributeChanges));
                            else
                                seasonDetails.Add(TactiqonUiTheme.MutedLabel(
                                    "Bez změny hlavních sledovaných atributů."));
                            seasonRow.Add(seasonDetails);
                            seasonRow.Add(TactiqonUiTheme.StatusChip(
                                "OVR " + record.PreviousOverallRating + " → " +
                                record.NewOverallRating + " (" + changeLabel + ")",
                                changeColor));
                            progressCard.Add(seasonRow);
                        }
                    }
                    playerCard.Add(progressCard);

                    playerCard.Add(TactiqonUiTheme.ActionButton("Otevřít hráčský profil", () =>
                    {
                        data.SelectPlayer(player.Id);
                        navigate(TactiqonScreen.PlayerDetail);
                    }));
                    roster.Add(playerCard);
                }
            };

            for (int i = 0; i < groupNames.Length; i++)
            {
                int groupIndex = i;
                Button button = CreateTacticalChoiceButton(groupNames[i], () => renderGroup(groupIndex));
                groupButtons.Add(button);
                groupRow.Add(button);
            }
            page.Add(groupRow);
            page.Add(search);
            page.Add(roster);
            search.RegisterValueChangedCallback(_ => renderGroup(selectedGroup));
            renderGroup(0);
        }

        private static void BuildScouting(VisualElement page, ITactiqonUiDataSource data,
            Action<TactiqonScreen> navigate)
        {
            page.Add(TactiqonUiTheme.Heading("Skauting", 25));
            page.Add(TactiqonUiTheme.MutedLabel("Objevuj hráče z celého světa a získávej přesnější odhady jejich schopností a potenciálu."));

            var staffCard = Card(true);
            staffCard.Add(TactiqonUiTheme.Heading("Skautský tým", 18));
            staffCard.Add(TactiqonUiTheme.MutedLabel(data.Scouts.Count + " / 3 skauti"));
            if (data.Scouts.Count == 0)
                staffCard.Add(TactiqonUiTheme.MutedLabel("Zatím nemáš žádného skauta. Bez skauta nelze vytvářet hráčské reporty."));
            foreach (ClubStaffMember scout in data.Scouts.OrderByDescending(item => item.Quality))
            {
                var scoutRow = TactiqonUiTheme.Row();
                scoutRow.style.alignItems = Align.Center;
                var scoutDetails = new VisualElement();
                scoutDetails.style.flexGrow = 1;
                scoutDetails.Add(TactiqonUiTheme.Heading(scout.Name, 14));
                scoutDetails.Add(TactiqonUiTheme.MutedLabel("Kvalita " + scout.Quality +
                    " • mzda " + scout.WeeklyWage.ToString("N0") + " € / týden"));
                scoutRow.Add(scoutDetails);
                scoutRow.Add(TactiqonUiTheme.ActionButton("Propustit", () =>
                {
                    if (data.FireScout(scout.Id)) navigate(TactiqonScreen.Scouting);
                }));
                staffCard.Add(scoutRow);
            }
            if (data.Scouts.Count < 3)
            {
                var hire = TactiqonUiTheme.ActionButton("Najmout skauta", () =>
                {
                    try
                    {
                        if (data.HireScout()) navigate(TactiqonScreen.Scouting);
                    }
                    catch (InvalidOperationException exception)
                    {
                        staffCard.Add(TactiqonUiTheme.MutedLabel(exception.Message));
                    }
                });
                staffCard.Add(hire);
                staffCard.Add(TactiqonUiTheme.MutedLabel("Nový skaut stojí 3 500–5 100 € týdně podle kvality."));
            }
            page.Add(staffCard);

            var reportsCard = Card();
            reportsCard.Add(TactiqonUiTheme.Heading("Skautské zprávy", 18));
            if (data.ScoutingReports.Count == 0)
                reportsCard.Add(TactiqonUiTheme.MutedLabel("Zatím nemáš žádné zprávy. Vyber hráče níže a nech skauta připravit první report."));
            foreach (ScoutingReport report in data.ScoutingReports)
            {
                var reportRow = new VisualElement();
                reportRow.Add(TactiqonUiTheme.Heading(report.PlayerName + " • " + PositionName(report.Position), 14));
                reportRow.Add(TactiqonUiTheme.MutedLabel("Aktuální úroveň: " +
                    report.EstimatedAbilityMin + "–" + report.EstimatedAbilityMax +
                    " • Rozvoj: " + report.EstimatedDevelopmentMin + "–" +
                    report.EstimatedDevelopmentMax));
                reportRow.Add(TactiqonUiTheme.MutedLabel("Skaut: " + report.ScoutQuality +
                    " kvality" + (report.AnalystQuality > 0
                        ? " • Analytik: " + report.AnalystQuality + " kvality"
                        : " • bez kontroly analytika") +
                    " • " + report.ReportDate.ToString("dd.MM.yyyy")));
                reportRow.Add(TactiqonUiTheme.MutedLabel("Kariérní výkony: " +
                    report.CareerAppearances + " záp. • " + report.CareerGoals + " G • " +
                    report.CareerAssists + " A • " + report.CareerShots + " střel"));
                reportRow.Add(TactiqonUiTheme.MutedLabel("Produktivita: " +
                    report.CareerGoalContributions + " G+A • " + report.CareerKeyPasses +
                    " klíč. přihrávek • " + report.CareerTackles + " zákroků"));
                reportRow.Add(TactiqonUiTheme.MutedLabel("Průměrná známka: " +
                    report.CareerAverageRating.ToString("0.00") + " • aktuální forma: " +
                    report.RecentFormRating.ToString("0.00") + " (" +
                    report.RecentFormMatchCount + " posledních zápasů)"));
                reportsCard.Add(reportRow);
            }
            page.Add(reportsCard);

            var targetsCard = Card();
            targetsCard.Add(TactiqonUiTheme.Heading("Hráči k prozkoumání", 18));
            if (data.Scouts.Count == 0)
                targetsCard.Add(TactiqonUiTheme.MutedLabel("Nejdřív najmi alespoň jednoho skauta."));
            else if (data.ScoutingTargets.Count == 0)
                targetsCard.Add(TactiqonUiTheme.MutedLabel("Momentálně nejsou dostupní žádní hráči k prozkoumání."));
            else
            {
                var search = new TextField("Jméno, pozice nebo klub");
                TactiqonUiTheme.StyleInput(search);
                search.style.marginTop = 6;
                targetsCard.Add(search);
                var results = new VisualElement();
                targetsCard.Add(results);
                Action<string> renderTargets = query =>
                {
                    results.Clear();
                    IEnumerable<Player> filtered = data.ScoutingTargets.Where(player =>
                    {
                        string clubName = data.GetPlayerClubName(player.Id);
                        return string.IsNullOrWhiteSpace(query) ||
                            player.FullName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                            player.PrimaryPosition.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                            clubName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
                    });
                    List<Player> matches = filtered.Take(26).ToList();
                    if (matches.Count == 0)
                    {
                        results.Add(TactiqonUiTheme.MutedLabel("Žádný hráč neodpovídá hledání."));
                        return;
                    }

                    bool hasMoreMatches = matches.Count > 25;
                    int visibleCount = Math.Min(25, matches.Count);
                    var reportedPlayerIds = new HashSet<string>(
                        data.ScoutingReports.Select(report => report.PlayerId), StringComparer.Ordinal);
                    for (int i = 0; i < visibleCount; i++)
                    {
                        Player player = matches[i];
                        var row = TactiqonUiTheme.Row();
                        row.style.alignItems = Align.Center;
                        var details = new VisualElement();
                        details.style.flexGrow = 1;
                        details.Add(TactiqonUiTheme.Heading(player.FullName, 14));
                        details.Add(TactiqonUiTheme.MutedLabel(PositionName(player.PrimaryPosition) +
                            " • " + player.Age + " let • " + data.GetPlayerClubName(player.Id)));
                        row.Add(details);
                        bool hasReport = reportedPlayerIds.Contains(player.Id);
                        row.Add(TactiqonUiTheme.ActionButton(hasReport ? "Obnovit report" : "Skautovat", () =>
                        {
                            try
                            {
                                if (data.ScoutPlayer(player.Id)) navigate(TactiqonScreen.Scouting);
                            }
                            catch (InvalidOperationException exception)
                            {
                                results.Add(TactiqonUiTheme.MutedLabel(exception.Message));
                            }
                        }));
                        results.Add(row);
                    }
                    if (hasMoreMatches)
                        results.Add(TactiqonUiTheme.MutedLabel("Zobrazeno 25 hráčů. Upřesni hledání pro další výsledky."));
                };
                search.RegisterValueChangedCallback(evt => renderTargets(evt.newValue));
                renderTargets(string.Empty);
            }
            page.Add(targetsCard);
        }

        private static void BuildStaff(VisualElement page, ITactiqonUiDataSource data,
            Action<TactiqonScreen> navigate)
        {
            page.Add(TactiqonUiTheme.Heading("Personál klubu", 25));
            page.Add(TactiqonUiTheme.MutedLabel("Spravuj trenéry, zdravotníky, skauty a další členy klubového vedení."));

            long staffWeeklyWages = data.StaffMembers.Sum(member => member.WeeklyWage);
            long playerWeeklyWages = Math.Max(0L, data.WeeklyWageTotal - staffWeeklyWages);
            float staffWageShare = data.WeeklyWageTotal <= 0 ? 0f :
                Mathf.Clamp01((float)staffWeeklyWages / data.WeeklyWageTotal) * 100f;
            var finances = Card(true);
            finances.Add(TactiqonUiTheme.Heading("Mzdový přehled", 17));
            var staffMetrics = TactiqonUiTheme.Row();
            staffMetrics.style.flexWrap = Wrap.Wrap;
            staffMetrics.Add(Metric(staffWeeklyWages.ToString("N0") + " €",
                "Mzdy personálu / týden", TactiqonUiTheme.Orange));
            staffMetrics.Add(Metric(playerWeeklyWages.ToString("N0") + " €",
                "Mzdy hráčů / týden", TactiqonUiTheme.Blue));
            staffMetrics.Add(Metric(staffWageShare.ToString("0") + " %",
                "Podíl personálu na mzdách"));
            finances.Add(staffMetrics);
            finances.Add(TactiqonUiTheme.MutedLabel("Zbývá z mzdového rozpočtu: " +
                Math.Max(0, data.WeeklyWageBudget - data.WeeklyWageTotal).ToString("N0") + " € / týden"));
            finances.Add(TactiqonUiTheme.MutedLabel("Celkem zaměstnanců: " + data.StaffMembers.Count));
            var totalWageBar = new ProgressBar();
            totalWageBar.lowValue = 0;
            totalWageBar.highValue = 100;
            float totalWageUsage = data.WeeklyWageBudget <= 0 ? 0f :
                Mathf.Clamp((float)data.WeeklyWageTotal / data.WeeklyWageBudget * 100f, 0f, 100f);
            totalWageBar.value = totalWageUsage;
            totalWageBar.title = "Využití celkového mzdového limitu • " +
                totalWageUsage.ToString("0") + " %";
            totalWageBar.style.height = 10;
            finances.Add(totalWageBar);
            page.Add(finances);

            var roles = new[]
            {
                StaffRole.HeadCoach, StaffRole.AssistantCoach, StaffRole.GoalkeepingCoach,
                StaffRole.FitnessCoach, StaffRole.YouthCoach, StaffRole.Physio, StaffRole.Scout,
                StaffRole.DirectorOfFootball, StaffRole.Analyst
            };
            foreach (StaffRole role in roles)
            {
                int count = data.StaffMembers.Count(member => member.Role == role);
                int capacity = StaffCapacityForUi(role);
                var card = Card();
                card.Add(TactiqonUiTheme.Heading(StaffRoleLabel(role), 16));
                card.Add(TactiqonUiTheme.MutedLabel(count + " / " + capacity + " zaměstnanců"));
                card.Add(TactiqonUiTheme.MutedLabel(StaffRoleEffectDescription(role)));

                foreach (ClubStaffMember member in data.StaffMembers.Where(item => item.Role == role)
                    .OrderByDescending(item => item.Quality))
                {
                    var row = TactiqonUiTheme.Row();
                    row.style.alignItems = Align.Center;
                    row.style.paddingTop = 8;
                    row.style.paddingBottom = 8;
                    var details = new VisualElement();
                    details.style.flexGrow = 1;
                    details.style.minWidth = 150;
                    details.Add(TactiqonUiTheme.Heading(member.Name, 14));
                    details.Add(TactiqonUiTheme.MutedLabel("Kvalita " + member.Quality +
                        " • zkušenosti " + member.ExperienceYears + " let"));
                    details.Add(TactiqonUiTheme.MutedLabel(member.WeeklyWage.ToString("N0") + " € / týden"));
                    var qualityBar = new ProgressBar();
                    qualityBar.lowValue = 0;
                    qualityBar.highValue = 100;
                    qualityBar.value = Mathf.Clamp(member.Quality, 0, 100);
                    qualityBar.title = "Kvalita " + member.Quality + " / 100";
                    qualityBar.style.height = 8;
                    qualityBar.style.maxWidth = 210;
                    details.Add(qualityBar);
                    row.Add(details);
                    row.Add(TactiqonUiTheme.ActionButton("Propustit", () =>
                    {
                        if (data.FireStaff(member.Id)) navigate(TactiqonScreen.Staff);
                    }));
                    card.Add(row);
                }

                if (count < capacity)
                {
                    card.Add(TactiqonUiTheme.ActionButton("Najmout", () =>
                    {
                        try
                        {
                            if (data.HireStaff(role)) navigate(TactiqonScreen.Staff);
                        }
                        catch (InvalidOperationException exception)
                        {
                            card.Add(TactiqonUiTheme.MutedLabel(exception.Message));
                        }
                    }));
                }
                else
                {
                    card.Add(TactiqonUiTheme.MutedLabel("Kapacita této pozice je naplněna."));
                }
                page.Add(card);
            }

            page.Add(TactiqonUiTheme.MutedLabel(
                "Kvalita zaměstnance určuje sílu jeho přínosu. Vlivy se kombinují s ostatními členy personálu."));
        }

        private static string StaffRoleEffectDescription(StaffRole role)
        {
            switch (role)
            {
                case StaffRole.HeadCoach:
                    return "Zvyšuje sezonní rozvoj všech hráčů.";
                case StaffRole.AssistantCoach:
                    return "Doplňuje hlavního trenéra a podporuje sezonní rozvoj.";
                case StaffRole.GoalkeepingCoach:
                    return "Zvyšuje sezonní rozvoj hráčů na pozici brankáře.";
                case StaffRole.FitnessCoach:
                    return "Podporuje sezonní rozvoj a každodenní obnovu kondice.";
                case StaffRole.YouthCoach:
                    return "Zvyšuje sezonní tréninkovou kvalitu hráčů U15 a U19. Jeho vliv se nekombinuje se seniorskými hráči.";
                case StaffRole.Physio:
                    return "Urychluje zotavení hráčů ze zranění.";
                case StaffRole.Scout:
                    return "Připravuje odhady schopností a potenciálu hráčů.";
                case StaffRole.DirectorOfFootball:
                    return "Zlepšuje vyjednávací pozici klubu při přestupech.";
                case StaffRole.Analyst:
                    return "Zpřesňuje skautské zprávy a odhady hráčů.";
                default:
                    return "Podporuje každodenní fungování klubu.";
            }
        }

        private static int StaffCapacityForUi(StaffRole role)
        {
            switch (role)
            {
                case StaffRole.HeadCoach: return 1;
                case StaffRole.AssistantCoach: return 2;
                case StaffRole.GoalkeepingCoach: return 1;
                case StaffRole.FitnessCoach: return 1;
                case StaffRole.YouthCoach: return 2;
                case StaffRole.Physio: return 2;
                case StaffRole.Scout: return 3;
                case StaffRole.DirectorOfFootball: return 1;
                case StaffRole.Analyst: return 2;
                default: return 0;
            }
        }

        private static string StaffRoleLabel(StaffRole role)
        {
            switch (role)
            {
                case StaffRole.HeadCoach: return "Hlavní trenér";
                case StaffRole.AssistantCoach: return "Asistenti trenéra";
                case StaffRole.GoalkeepingCoach: return "Trenér brankářů";
                case StaffRole.FitnessCoach: return "Kondiční trenér";
                case StaffRole.YouthCoach: return "Trenéři mládeže";
                case StaffRole.Physio: return "Fyzioterapeuti";
                case StaffRole.Scout: return "Skauti";
                case StaffRole.DirectorOfFootball: return "Sportovní ředitel";
                case StaffRole.Analyst: return "Analytici";
                default: return role.ToString();
            }
        }

        private static void BuildPress(VisualElement page, ITactiqonUiDataSource data,
            Action<TactiqonScreen> navigate)
        {
            page.Add(TactiqonUiTheme.Heading("Média a tiskové konference", 25));
            page.Add(TactiqonUiTheme.MutedLabel("Komunikuj za klub. Tvoje veřejná vyjádření ovlivňují důvěru vedení, morálku týmu a vztah s médii."));

            var standing = Card(true);
            standing.Add(TactiqonUiTheme.Heading("Vztahy s médii", 18));
            standing.Add(Metric(data.MediaReputation.ToString() + " / 100", "Mediální reputace"));
            standing.Add(TactiqonUiTheme.MutedLabel(data.CanHoldPressConference
                ? "Můžeš uspořádat tiskovou konferenci."
                : "Další tiskovou konferenci můžeš uspořádat po uplynutí sedmi kariérních dní."));
            page.Add(standing);

            var actions = Card();
            actions.Add(TactiqonUiTheme.Heading("Vyber přístup k médiím", 17));
            AddPressAction(actions, data, navigate, "Podpořit hráče",
                "Veřejně se postav za tým. Výrazně posílíš morálku a důvěru vedení.",
                PressConferenceApproach.BackTheSquad);
            AddPressAction(actions, data, navigate, "Vyžadovat reakci",
                "Nastav vyšší nároky. Důvěra vedení mírně vzroste, ale morálka může klesnout.",
                PressConferenceApproach.DemandReaction);
            AddPressAction(actions, data, navigate, "Ocenit fanoušky",
                "Poděkuj fanouškům a posil vztahy s médii i kabinou.",
                PressConferenceApproach.PraiseSupporters);
            AddPressAction(actions, data, navigate, "Snížit tlak",
                "Sejmi část očekávání z týmu a ukaž vedení klidný přístup.",
                PressConferenceApproach.ReducePressure);
            page.Add(actions);

            var history = Card();
            history.Add(TactiqonUiTheme.Heading("Historie tiskových konferencí", 17));
            if (data.PressConferenceHistory.Count == 0)
                history.Add(TactiqonUiTheme.MutedLabel("Zatím jsi za klub nevystoupil před médii."));
            else
                foreach (PressConferenceRecord record in data.PressConferenceHistory)
                {
                    history.Add(TactiqonUiTheme.Heading(record.Date.ToString("d.M.yyyy") + " • " +
                        PressApproachName(record.Approach), 14));
                    history.Add(TactiqonUiTheme.MutedLabel("Mediální reputace " +
                        Signed(record.ReputationAfter - record.ReputationBefore) +
                        " • morálka " + Signed(record.TeamMoraleAfter - record.TeamMoraleBefore) +
                        " • důvěra vedení " + Signed(record.ManagementTrustAfter - record.ManagementTrustBefore) +
                        " • nálada fanoušků " + Signed(record.SupporterMoodAfter - record.SupporterMoodBefore)));
                }
            page.Add(history);
            page.Add(TactiqonUiTheme.ActionButton("Zpět do oddělení", () => navigate(TactiqonScreen.Departments)));
        }

        private static void AddPressAction(VisualElement parent, ITactiqonUiDataSource data,
            Action<TactiqonScreen> navigate, string title, string description,
            PressConferenceApproach approach)
        {
            var row = TactiqonUiTheme.Row();
            row.style.alignItems = Align.Stretch;
            row.style.paddingTop = 8;
            row.style.paddingBottom = 8;
            var details = new VisualElement();
            details.style.flexGrow = 1;
            details.style.minWidth = 150;
            details.Add(TactiqonUiTheme.Heading(title, 14));
            details.Add(TactiqonUiTheme.MutedLabel(description));
            row.Add(details);
            var button = TactiqonUiTheme.ActionButton("Vystoupit", () =>
            {
                if (data.HoldPressConference(approach)) navigate(TactiqonScreen.Press);
            });
            button.SetEnabled(data.CanHoldPressConference);
            row.Add(button);
            parent.Add(row);
        }

        private static string PressApproachName(PressConferenceApproach approach)
        {
            switch (approach)
            {
                case PressConferenceApproach.BackTheSquad: return "Podpora hráčů";
                case PressConferenceApproach.DemandReaction: return "Požadavek na reakci";
                case PressConferenceApproach.PraiseSupporters: return "Poděkování fanouškům";
                case PressConferenceApproach.ReducePressure: return "Snížení tlaku";
                default: return approach.ToString();
            }
        }

        private static string Signed(int value) => value > 0 ? "+" + value : value.ToString();

        private static void BuildSettings(VisualElement page)
        {
            page.Add(TactiqonUiTheme.Heading("Ovládání a zobrazení", 25));
            page.Add(TactiqonUiTheme.MutedLabel(
                "Uprav si zápasovou prezentaci. Nastavení se ukládá automaticky a zůstane zachované po restartu hry."));

            var matchPresentation = Card(true);
            matchPresentation.Add(TactiqonUiTheme.Heading("Zápasová prezentace", 18));
            var animatedPitch = new Toggle("Zobrazovat animované hřiště během zápasu")
            {
                value = TactiqonUiPreferences.ShowAnimatedMatchPitch
            };
            animatedPitch.style.color = TactiqonUiTheme.Text;
            animatedPitch.style.marginTop = 8;
            animatedPitch.style.marginBottom = 8;
            animatedPitch.RegisterValueChangedCallback(evt =>
                TactiqonUiPreferences.ShowAnimatedMatchPitch = evt.newValue);
            matchPresentation.Add(animatedPitch);
            matchPresentation.Add(TactiqonUiTheme.MutedLabel(
                "Animované hřiště využívá dodatečné vykreslování. Pokud chceš šetřit výkon nebo baterii, nech tuto možnost vypnutou."));
            var cameraChoices = new List<string>(TactiqonUiPreferences.MatchPitchCameraLabels);
            var cameraMode = new DropdownField("Výchozí kamera", cameraChoices,
                TactiqonUiPreferences.DefaultMatchPitchCameraIndex);
            TactiqonUiTheme.StyleInput(cameraMode);
            cameraMode.RegisterValueChangedCallback(evt =>
            {
                int selected = cameraChoices.IndexOf(evt.newValue);
                if (selected >= 0)
                    TactiqonUiPreferences.DefaultMatchPitchCameraMode =
                        (MatchPitchCameraMode)selected;
            });
            matchPresentation.Add(cameraMode);
            page.Add(matchPresentation);

            var display = Card(true);
            display.Add(TactiqonUiTheme.Heading("Mobilní zobrazení", 18));
            display.Add(TactiqonUiTheme.StatusChip("PORTRÉTNÍ REŽIM", TactiqonUiTheme.Blue));
            display.Add(TactiqonUiTheme.MutedLabel(
                "Rozhraní používá větší dotykové prvky, přizpůsobuje šířku karet displeji a respektuje bezpečné okraje kolem výřezu a systémových gest."));
            display.Add(TactiqonUiTheme.MutedLabel(
                "Pro pohodlné ovládání drž telefon na výšku a posouvej dlouhé obrazovky svisle."));
            page.Add(display);

            var navigation = Card();
            navigation.Add(TactiqonUiTheme.Heading("Navigace", 18));
            navigation.Add(TactiqonUiTheme.MutedLabel(
                "Spodní lišta zůstává na místě. Domů otevře klubový přehled, Tým soupisku, Zápasy zápasový hub, Trh přestupy a Více ostatní oddělení."));
            navigation.Add(TactiqonUiTheme.MutedLabel(
                "Na hlavní obrazovce můžeš vodorovným tahem přecházet mezi klubovým přehledem, dalším zápasem a rychlými odkazy."));
            page.Add(navigation);

            var tactics = Card();
            tactics.Add(TactiqonUiTheme.Heading("Soupiska a taktika", 18));
            tactics.Add(TactiqonUiTheme.MutedLabel(
                "Klepnutím na hráče otevřeš jeho profil. Na obrazovce Tým a taktika můžeš hráčskou kartu podržet a přetáhnout na jiné místo v sestavě nebo mezi základní jedenáctkou a náhradníky."));
            tactics.Add(TactiqonUiTheme.MutedLabel(
                "Klepnutím na kartu hráče jej vybereš pro nastavení individuální role a herního zaměření."));
            page.Add(tactics);

            var match = Card();
            match.Add(TactiqonUiTheme.Heading("Zápasový den", 18));
            match.Add(TactiqonUiTheme.MutedLabel(
                "V zápasovém hubu používej velká tlačítka pro spuštění, pozastavení a zrychlení přenosu. Střídání a taktické změny se zadávají v příslušných ovládacích panelech."));
            page.Add(match);
        }

        private static void BuildDepartments(VisualElement page, Action<TactiqonScreen> navigate)
        {
            page.Add(TactiqonUiTheme.Heading("Všechna oddělení", 25));
            page.Add(TactiqonUiTheme.MutedLabel("Kompletní přístup ke správě klubu a všem herním sekcím."));

            var club = Card(true);
            club.Add(TactiqonUiTheme.Heading("Klub a zázemí", 17));
            AddShortcut(club, "Přehled klubu", () => navigate(TactiqonScreen.Club));
            AddShortcut(club, "Finance", () => navigate(TactiqonScreen.Finances));
            AddShortcut(club, "Média a tiskové konference", () => navigate(TactiqonScreen.Press));
            page.Add(club);

            var squad = Card();
            squad.Add(TactiqonUiTheme.Heading("Sportovní úsek", 17));
            AddShortcut(squad, "Taktika a sestava", () => navigate(TactiqonScreen.Squad));
            AddShortcut(squad, "Akademie", () => navigate(TactiqonScreen.Academy));
            AddShortcut(squad, "Tréninkové centrum", () => navigate(TactiqonScreen.Training));
            AddShortcut(squad, "Skauting", () => navigate(TactiqonScreen.Scouting));
            AddShortcut(squad, "Personál klubu", () => navigate(TactiqonScreen.Staff));
            AddShortcut(squad, "Přestupový trh", () => navigate(TactiqonScreen.Transfers));
            page.Add(squad);

            var analysis = Card();
            analysis.Add(TactiqonUiTheme.Heading("Soutěže a analýza", 17));
            AddShortcut(analysis, "Soutěže a tabulky", () => navigate(TactiqonScreen.Competitions));
            AddShortcut(analysis, "Statistiky", () => navigate(TactiqonScreen.Statistics));
            page.Add(analysis);

            var preferences = Card();
            preferences.Add(TactiqonUiTheme.Heading("Hra", 17));
            AddShortcut(preferences, "Nastavení", () => navigate(TactiqonScreen.Settings));
            page.Add(preferences);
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

        private static VisualElement Metric(string value, string caption, Color? accent = null)
        {
            var item = new VisualElement();
            item.style.flexGrow = 1;
            TactiqonUiTheme.StyleMetric(item);
            var number = TactiqonUiTheme.Heading(value, 18);
            number.style.color = accent ?? TactiqonUiTheme.Orange;
            item.Add(number);
            item.Add(TactiqonUiTheme.MutedLabel(caption, 11));
            return item;
        }

        private static void AddAttributeBar(VisualElement parent, string label, int value)
        {
            var row = new VisualElement();
            row.style.marginBottom = 5;
            var heading = TactiqonUiTheme.Row();
            var name = new Label(label);
            name.style.flexGrow = 1;
            name.style.color = TactiqonUiTheme.Text;
            var score = new Label(value.ToString());
            score.style.color = TactiqonUiTheme.RatingColor(value);
            score.style.unityFontStyleAndWeight = UnityEngine.FontStyle.Bold;
            heading.Add(name);
            heading.Add(score);
            row.Add(heading);

            var bar = new ProgressBar();
            bar.lowValue = 0;
            bar.highValue = 100;
            bar.value = value;
            bar.title = string.Empty;
            bar.style.height = 7;
            bar.style.marginTop = 3;
            row.Add(bar);
            parent.Add(row);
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
            row.style.width = Length.Percent(100);
            row.style.minWidth = 0;
            row.style.flexShrink = 0;
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.justifyContent = Justify.SpaceBetween;
            row.style.backgroundColor = TactiqonUiTheme.Surface;
            row.style.borderBottomWidth = 1;
            row.style.borderBottomColor = TactiqonUiTheme.Border;
            row.style.borderTopLeftRadius = 11;
            row.style.borderTopRightRadius = 11;
            row.style.borderBottomLeftRadius = 11;
            row.style.borderBottomRightRadius = 11;
            row.style.minHeight = 82;
            row.style.marginBottom = 6;
            row.style.paddingLeft = 10;
            row.style.paddingRight = 10;
            row.style.paddingTop = 10;
            row.style.paddingBottom = 10;
            var avatar = new VisualElement();
            avatar.style.width = 42;
            avatar.style.height = 42;
            avatar.style.flexShrink = 0;
            avatar.style.alignItems = Align.Center;
            avatar.style.justifyContent = Justify.Center;
            avatar.style.marginRight = 10;
            avatar.style.backgroundColor = PlayerCardTierBackground(Overall(player));
            avatar.style.borderTopWidth = 2;
            avatar.style.borderBottomWidth = 2;
            avatar.style.borderLeftWidth = 2;
            avatar.style.borderRightWidth = 2;
            avatar.style.borderTopColor = PlayerCardTierColor(Overall(player));
            avatar.style.borderBottomColor = PlayerCardTierColor(Overall(player));
            avatar.style.borderLeftColor = PlayerCardTierColor(Overall(player));
            avatar.style.borderRightColor = PlayerCardTierColor(Overall(player));
            avatar.style.borderTopLeftRadius = 21;
            avatar.style.borderTopRightRadius = 21;
            avatar.style.borderBottomLeftRadius = 21;
            avatar.style.borderBottomRightRadius = 21;
            var initials = new Label(ClubMonogram(player.FullName));
            initials.style.color = PlayerCardTierColor(Overall(player));
            initials.style.fontSize = 15;
            initials.style.unityFontStyleAndWeight = FontStyle.Bold;
            initials.style.unityTextAlign = TextAnchor.MiddleCenter;
            avatar.Add(initials);
            row.Add(avatar);
            var left = new VisualElement();
            left.style.flexGrow = 1;
            left.style.flexShrink = 1;
            left.style.minWidth = 0;
            left.Add(TactiqonUiTheme.Heading(player.FullName, 15));
            left.Add(TactiqonUiTheme.MutedLabel(PositionName(player.PrimaryPosition) + " • " + player.Age + " let"));
            row.Add(left);
            var right = new VisualElement();
            right.style.alignItems = Align.FlexEnd;
            right.style.flexShrink = 0;
            right.style.minWidth = 88;
            right.Add(TactiqonUiTheme.StatusChip("OVR " + Overall(player),
                PlayerCardTierColor(Overall(player))));
            var condition = TactiqonUiTheme.MutedLabel("Kondice " + player.Condition.Fitness + " %");
            condition.style.color = TactiqonUiTheme.ConditionColor(player.Condition.Fitness);
            condition.style.unityFontStyleAndWeight = FontStyle.Bold;
            right.Add(condition);
            var fitnessBar = new ProgressBar();
            fitnessBar.lowValue = 0;
            fitnessBar.highValue = 100;
            fitnessBar.value = Mathf.Clamp(player.Condition.Fitness, 0, 100);
            fitnessBar.title = string.Empty;
            fitnessBar.style.width = 84;
            fitnessBar.style.height = 6;
            fitnessBar.style.marginTop = 3;
            right.Add(fitnessBar);
            string availability = player.Condition.IsInjured ? "Zraněný" :
                player.Condition.IsInRehabilitation ? "Rehabilitace" :
                player.Condition.IsMatchFit ? "Připraven" : "Mimo ideální kondici";
            Color availabilityColor = player.Condition.IsInjured ? TactiqonUiTheme.Red :
                player.Condition.IsInRehabilitation ? TactiqonUiTheme.Yellow :
                player.Condition.IsMatchFit ? TactiqonUiTheme.Green : TactiqonUiTheme.Blue;
            right.Add(TactiqonUiTheme.StatusChip(availability, availabilityColor));
            row.Add(right);
            parent.Add(row);
        }

        private static int Overall(Player player)
        {
            return player.OverallRating;
        }

        private static string PersonalityName(string personality)
        {
            switch (personality)
            {
                case "Model professional": return "Příkladný profesionál";
                case "Relentless competitor": return "Neúnavný bojovník";
                case "Career-driven": return "Kariérně ambiciózní";
                case "Loyal team player": return "Věrný týmový hráč";
                case "Calm presence": return "Klidná osobnost";
                case "Natural leader": return "Přirozený vůdce";
                default: return "Vyrovnaná osobnost";
            }
        }

        private static string PlayingStyleName(string style)
        {
            switch (style)
            {
                case "Sweeper keeper": return "Brankář s rolí libera";
                case "Line goalkeeper": return "Čárový brankář";
                case "Front-foot defender": return "Agresivní stoper";
                case "Cover defender": return "Zajišťující stoper";
                case "Attacking full-back": return "Ofenzivní krajní obránce";
                case "Defensive full-back": return "Defenzivní krajní obránce";
                case "Ball-winning midfielder": return "Bojovný záložník";
                case "Holding midfielder": return "Defenzivní štít";
                case "Box-to-box midfielder": return "Záložník box-to-box";
                case "Progressive midfielder": return "Konstruktivní záložník";
                case "Creative playmaker": return "Tvůrce hry";
                case "Inverted winger": return "Invertované křídlo";
                case "Direct winger": return "Průnikové křídlo";
                case "Pressing forward": return "Presující útočník";
                case "Target forward": return "Hrotový útočník";
                case "Advanced runner": return "Náběhový útočník";
                case "Long-shot forward": return "Střelec z dálky";
                case "Creative dribbler": return "Kreativní driblér";
                case "Ball winner": return "Ziskový hráč";
                case "High-risk attacker": return "Rizikový útočník";
                case "Positional specialist": return "Pozičně disciplinovaný hráč";
                case "Link-up player": return "Kombinační hráč";
                default: return "Vyvážený herní styl";
            }
        }

        private static string SquadPositionGroup(string position)
        {
            if (string.IsNullOrWhiteSpace(position)) return "Záložníci";
            string value = position.ToLowerInvariant();
            if (value.Contains("goalkeeper") || value == "gk") return "Brankáři";
            if (value.Contains("defender") || value.Contains("back") ||
                value == "cb" || value == "lb" || value == "rb" ||
                value == "lwb" || value == "rwb") return "Obránci";
            if (value.Contains("forward") || value.Contains("strik") ||
                value == "st" || value == "cf") return "Útočníci";
            return "Záložníci";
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