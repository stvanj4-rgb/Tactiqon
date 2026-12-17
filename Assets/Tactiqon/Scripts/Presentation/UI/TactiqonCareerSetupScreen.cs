using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Tactiqon.Domain;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Competitions;

namespace Tactiqon.Presentation.UI
{
    /// <summary>First-run career setup: choose any generated club from the complete football world.</summary>
    internal static class TactiqonCareerSetupScreen
    {
        public static VisualElement Build(GeneratedFootballWorld world, Action<string> onStartCareer, Action onContinueCareer = null)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (onStartCareer == null) throw new ArgumentNullException(nameof(onStartCareer));

            var root = new VisualElement();
            TactiqonUiTheme.StyleScreen(root);
            var intro = new VisualElement();
            TactiqonUiTheme.StyleCard(intro, true);
            intro.style.marginTop = 8;
            intro.style.paddingTop = 16;
            intro.style.paddingBottom = 16;
            var eyebrow = new Label("NOVÝ ZAČÁTEK");
            eyebrow.style.fontSize = 11;
            eyebrow.style.color = TactiqonUiTheme.Orange;
            eyebrow.style.unityFontStyleAndWeight = FontStyle.Bold;
            eyebrow.style.letterSpacing = 1f;
            intro.Add(eyebrow);
            intro.Add(TactiqonUiTheme.Heading("Vyber svůj klub", 24));
            var introText = TactiqonUiTheme.MutedLabel("Rozhodni, kde začne tvoje cesta. Každý klub má vlastní kádr, finance i ambice.");
            introText.style.fontSize = 14;
            intro.Add(introText);
            var worldFacts = TactiqonUiTheme.Row();
            worldFacts.style.marginTop = 10;
            worldFacts.Add(TactiqonUiTheme.StatusChip("5 ZEMÍ", TactiqonUiTheme.Blue));
            worldFacts.Add(TactiqonUiTheme.StatusChip("340 KLUBŮ", TactiqonUiTheme.Orange));
            intro.Add(worldFacts);
            root.Add(intro);
            if (onContinueCareer != null)
            {
                var continueButton = TactiqonUiTheme.ActionButton(
                    "Pokračovat v uložené kariéře", onContinueCareer, true);
                continueButton.style.marginTop = 10;
                root.Add(continueButton);
            }

            var countryNames = world.World.Countries.Select(country => country.Name).ToList();
            var countryPicker = new DropdownField("Země", countryNames, 0);
            countryPicker.style.marginTop = 5;
            countryPicker.style.marginBottom = 8;
            countryPicker.style.width = Length.Percent(100);
            countryPicker.style.minHeight = 56;
            root.Add(countryPicker);

            FootballCountry initialCountry = world.World.Countries[0];
            var leagueNames = initialCountry.Leagues.Select(league => league.Name).ToList();
            var leaguePicker = new DropdownField("Soutěž", leagueNames, 0);
            leaguePicker.style.marginBottom = 8;
            leaguePicker.style.width = Length.Percent(100);
            leaguePicker.style.minHeight = 56;
            root.Add(leaguePicker);

            var search = new TextField("Hledat klub");
            search.style.marginBottom = 10;
            search.style.width = Length.Percent(100);
            search.style.minHeight = 56;
            root.Add(search);

            var selectedSummary = new Label("Vyber klub ze seznamu.");
            selectedSummary.style.color = TactiqonUiTheme.Text;
            selectedSummary.style.fontSize = 13;
            selectedSummary.style.unityFontStyleAndWeight = FontStyle.Bold;
            selectedSummary.style.backgroundColor = TactiqonUiTheme.SurfaceRaised;
            selectedSummary.style.paddingLeft = 11;
            selectedSummary.style.paddingRight = 11;
            selectedSummary.style.paddingTop = 10;
            selectedSummary.style.paddingBottom = 10;
            selectedSummary.style.marginBottom = 10;
            selectedSummary.style.borderTopLeftRadius = 9;
            selectedSummary.style.borderTopRightRadius = 9;
            selectedSummary.style.borderBottomLeftRadius = 9;
            selectedSummary.style.borderBottomRightRadius = 9;
            root.Add(selectedSummary);

            // Use the outer page scroller for the entire setup flow. A nested
            // vertical scroller makes touch gestures unreliable on Android.
            var clubList = new VisualElement();
            clubList.style.flexGrow = 1;
            root.Add(clubList);

            string selectedCountryId = initialCountry.Id;
            int selectedTier = 1;

            Action refreshLeagues = () =>
            {
                FootballCountry country = world.World.Countries.First(item => item.Id == selectedCountryId);
                leaguePicker.choices = country.Leagues.Select(league => league.Name).ToList();
                selectedTier = 1;
                leaguePicker.index = 0;
            };

            Action refreshClubs = () =>
            {
                FootballCountry country = world.World.Countries.First(item => item.Id == selectedCountryId);
                LeagueDefinition league = country.Leagues.First(item => item.Tier == selectedTier);
                string query = (search.value ?? string.Empty).Trim();
                List<Club> clubs = league.ClubIds
                    .Where(id => world.Clubs.ContainsKey(id))
                    .Select(id => world.Clubs[id])
                    .Where(club => string.IsNullOrEmpty(query) ||
                        club.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    .OrderBy(club => club.Name, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                clubList.Clear();
                selectedSummary.text = clubs.Count == 0
                    ? "Pro toto hledání nebyl nalezen žádný klub."
                    : clubs.Count + (clubs.Count == 1 ? " klub v soutěži" : " klubů v soutěži");

                foreach (Club club in clubs)
                {
                    double average = club.Squad.Count == 0 ? 0 : club.Squad.Average(player =>
                        (player.Attributes.Pace + player.Attributes.Shooting + player.Attributes.Passing +
                         player.Attributes.Technique + player.Attributes.Defending + player.Attributes.Physical +
                         player.Attributes.Stamina) / 7.0);
                    var card = new VisualElement();
                    card.style.flexDirection = FlexDirection.Row;
                    card.style.alignItems = Align.Center;
                    card.style.justifyContent = Justify.SpaceBetween;
                    card.style.paddingLeft = 14;
                    card.style.paddingRight = 12;
                    card.style.paddingTop = 13;
                    card.style.paddingBottom = 13;
                    card.style.minHeight = 86;
                    card.style.marginBottom = 8;
                    card.style.backgroundColor = TactiqonUiTheme.SurfaceRaised;
                    card.style.borderTopLeftRadius = 12;
                    card.style.borderTopRightRadius = 12;
                    card.style.borderBottomLeftRadius = 12;
                    card.style.borderBottomRightRadius = 12;

                    var clubMark = new VisualElement();
                    clubMark.style.width = 42;
                    clubMark.style.height = 42;
                    clubMark.style.flexShrink = 0;
                    clubMark.style.marginRight = 10;
                    clubMark.style.alignItems = Align.Center;
                    clubMark.style.justifyContent = Justify.Center;
                    clubMark.style.backgroundColor = TactiqonUiTheme.Surface;
                    clubMark.style.borderTopLeftRadius = 12;
                    clubMark.style.borderTopRightRadius = 12;
                    clubMark.style.borderBottomLeftRadius = 12;
                    clubMark.style.borderBottomRightRadius = 12;
                    clubMark.style.borderTopWidth = 2;
                    clubMark.style.borderBottomWidth = 2;
                    clubMark.style.borderLeftWidth = 2;
                    clubMark.style.borderRightWidth = 2;
                    clubMark.style.borderTopColor = TactiqonUiTheme.Orange;
                    clubMark.style.borderBottomColor = TactiqonUiTheme.Orange;
                    clubMark.style.borderLeftColor = TactiqonUiTheme.Orange;
                    clubMark.style.borderRightColor = TactiqonUiTheme.Orange;
                    string[] clubWords = club.Name.Split(new[] { ' ', '-', '.' }, StringSplitOptions.RemoveEmptyEntries);
                    string clubInitials = clubWords.Length >= 2
                        ? char.ToUpperInvariant(clubWords[0][0]).ToString() + char.ToUpperInvariant(clubWords[1][0])
                        : new string(club.Name.Where(char.IsLetterOrDigit).Take(2).Select(char.ToUpperInvariant).ToArray());
                    var clubMarkText = new Label(string.IsNullOrEmpty(clubInitials) ? "FC" : clubInitials);
                    clubMarkText.style.color = TactiqonUiTheme.Orange;
                    clubMarkText.style.fontSize = 15;
                    clubMarkText.style.unityFontStyleAndWeight = FontStyle.Bold;
                    clubMarkText.style.unityTextAlign = TextAnchor.MiddleCenter;
                    clubMark.Add(clubMarkText);
                    card.Add(clubMark);

                    var details = new VisualElement();
                    details.style.flexGrow = 1;
                    details.style.minWidth = 0;
                    var name = new Label(club.Name);
                    name.style.fontSize = 15;
                    name.style.unityFontStyleAndWeight = FontStyle.Bold;
                    name.style.color = TactiqonUiTheme.Text;
                    details.Add(name);
                    var quality = new Label("Průměr atributů kádru: " + Math.Round(average) + " / 100");
                    quality.style.fontSize = 12;
                    quality.style.color = TactiqonUiTheme.Muted;
                    details.Add(quality);
                    var strength = new ProgressBar();
                    strength.lowValue = 0;
                    strength.highValue = 100;
                    strength.value = Mathf.Clamp((float)average, 0, 100);
                    strength.title = "Síla kádru";
                    strength.style.height = 9;
                    strength.style.marginTop = 5;
                    strength.style.maxWidth = 190;
                    details.Add(strength);
                    card.Add(details);

                    var choose = new Button(() => onStartCareer(club.Id)) { text = "Vybrat" };
                    choose.style.minHeight = 58;
                    choose.style.minWidth = 88;
                    choose.style.flexShrink = 0;
                    choose.style.backgroundColor = TactiqonUiTheme.Orange;
                    choose.style.color = Color.white;
                    choose.style.unityFontStyleAndWeight = FontStyle.Bold;
                    card.Add(choose);
                    clubList.Add(card);
                }
            };

            countryPicker.RegisterValueChangedCallback(change =>
            {
                int index = countryNames.IndexOf(change.newValue);
                if (index < 0) return;
                selectedCountryId = world.World.Countries[index].Id;
                refreshLeagues();
                refreshClubs();
            });
            leaguePicker.RegisterValueChangedCallback(change =>
            {
                selectedTier = Math.Max(1, leaguePicker.index + 1);
                refreshClubs();
            });
            search.RegisterValueChangedCallback(_ => refreshClubs());

            refreshClubs();
            return root;
        }
    }
}
