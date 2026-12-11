using System;
using UnityEngine.UIElements;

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
                case TactiqonScreen.Squad: BuildSquad(page, navigate); break;
                case TactiqonScreen.PlayerDetail: BuildPlayerDetail(page, navigate); break;
                case TactiqonScreen.Tactics: BuildTactics(page, navigate); break;
                case TactiqonScreen.Matches: BuildMatches(page, data, navigate); break;
                case TactiqonScreen.Transfers: BuildTransfers(page, navigate); break;
                case TactiqonScreen.Academy: BuildSimple(page, "Akademie", "U19 • U15 • rozvoj talentů", "Přehled akademie", "Tréninkový plán", "Mladí hráči"); break;
                case TactiqonScreen.Finances: BuildSimple(page, "Finance klubu", "Rozpočet, mzdy a příjmy", "Přehled rozpočtu", "Příjmy a výdaje", "Sponzorské smlouvy"); break;
                case TactiqonScreen.Competitions: BuildSimple(page, "Soutěže", "Ligy, poháry a evropské turnaje", "Ligová tabulka", "Kalendář zápasů", "Historie trofejí"); break;
                case TactiqonScreen.Statistics: BuildSimple(page, "Statistiky", "Výkony týmu a dlouhodobé rekordy", "Statistiky mužstva", "Hráčské žebříčky", "Historie klubu"); break;
                case TactiqonScreen.Club: BuildSimple(page, "Klub", "Stadion, fanoušci a vedení", "Stadion a kapacita", "Fanoušci", "Zaměstnanci"); break;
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
            stats.Add(Metric(data.LeaguePosition.ToString() + ".", "Pozice v lize"));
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

        private static void BuildSquad(VisualElement page, Action<TactiqonScreen> navigate)
        {
            page.Add(TactiqonUiTheme.Heading("Soupiska", 25));
            page.Add(TactiqonUiTheme.MutedLabel("A-tým  •  hráči, role a připravenost"));
            var card = Card();
            AddPlayer(card, "Brankář", "Brankář", "82", "94 %", navigate);
            AddPlayer(card, "Stoper", "Obránce", "79", "88 %", navigate);
            AddPlayer(card, "Kapitán", "Záložník", "86", "91 %", navigate);
            AddPlayer(card, "Útočník", "Útočník", "84", "76 %", navigate);
            page.Add(card);
            page.Add(TactiqonUiTheme.ActionButton("Otevřít taktiku a sestavu", () => navigate(TactiqonScreen.Tactics), true));
        }

        private static void BuildPlayerDetail(VisualElement page, Action<TactiqonScreen> navigate)
        {
            page.Add(TactiqonUiTheme.Heading("Profil hráče", 25));
            page.Add(TactiqonUiTheme.MutedLabel("Ukázkový profil • data budou napojena na kariéru"));
            var hero = Card(true);
            hero.Add(TactiqonUiTheme.Heading("Kapitán", 23));
            hero.Add(TactiqonUiTheme.MutedLabel("Záložník  •  26 let  •  Pravá noha"));
            var metrics = TactiqonUiTheme.Row();
            metrics.Add(Metric("86", "Celkové hodnocení"));
            metrics.Add(Metric("91 %", "Kondice"));
            metrics.Add(Metric("78", "Potenciál"));
            hero.Add(metrics);
            page.Add(hero);
            AddOption(page, "Výkonnost", "Forma, zápasová hodnocení a kariérní statistiky");
            AddOption(page, "Smlouva", "Mzda, délka kontraktu a přestupová hodnota");
            AddOption(page, "Trénink", "Rozvoj atributů a individuální plán");
            page.Add(TactiqonUiTheme.ActionButton("Zpět na soupisku", () => navigate(TactiqonScreen.Squad), true));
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
            var card = Card(true);
            card.Add(TactiqonUiTheme.MutedLabel("NÁSLEDUJÍCÍ UTKÁNÍ"));
            card.Add(TactiqonUiTheme.Heading(data.ClubName + "  –  " + data.NextOpponent, 19));
            card.Add(TactiqonUiTheme.MutedLabel(data.NextMatchLabel));
            card.Add(TactiqonUiTheme.ActionButton("Předzápasová příprava", () => navigate(TactiqonScreen.Tactics), true));
            page.Add(card);
            var live = Card();
            live.Add(TactiqonUiTheme.Heading("Zápasový přehled", 17));
            live.Add(TactiqonUiTheme.MutedLabel("Živé skóre, časová osa událostí a statistiky budou čerpány z LiveMatchController."));
            live.Add(TactiqonUiTheme.ActionButton("Připravit sestavu", () => navigate(TactiqonScreen.Tactics)));
            page.Add(live);
            BuildSimple(page, "Program", "Nedávné výsledky a nadcházející utkání", "Poslední výsledky", "Kompletní kalendář", "Tabulka soutěže");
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

        private static void AddPlayer(VisualElement parent, string name, string position, string rating, string fitness, Action<TactiqonScreen> navigate)
        {
            var row = new Button(() => navigate(TactiqonScreen.PlayerDetail));
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.justifyContent = Justify.SpaceBetween;
            row.style.backgroundColor = TactiqonUiTheme.Surface;
            row.style.borderBottomWidth = 1;
            row.style.borderBottomColor = TactiqonUiTheme.Border;
            row.style.paddingLeft = 4;
            row.style.paddingRight = 4;
            row.style.justifyContent = Justify.SpaceBetween;
            row.style.paddingTop = 9;
            row.style.paddingBottom = 9;
            var left = new VisualElement();
            left.Add(TactiqonUiTheme.Heading(name, 15));
            left.Add(TactiqonUiTheme.MutedLabel(position));
            row.Add(left);
            var right = new VisualElement();
            right.Add(TactiqonUiTheme.Heading(rating + " OVR", 15));
            right.Add(TactiqonUiTheme.MutedLabel("Kondice " + fitness));
            row.Add(right);
            parent.Add(row);
        }
    }
}