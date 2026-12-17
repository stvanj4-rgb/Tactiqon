using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace Tactiqon.Domain
{
    /// <summary>Country-specific fictional player name pools shared by senior and academy generation.</summary>
    [NoAutoStaticsCleanup]
    public static class PlayerNameDatabase
    {
        private sealed class NamePool
        {
            public readonly string[] FirstNames;
            public readonly string[] LastNames;
            public NamePool(string[] firstNames, string[] lastNames) { FirstNames = firstNames; LastNames = lastNames; }
        }

        private static readonly Dictionary<string, NamePool> Pools =
            new Dictionary<string, NamePool>(StringComparer.OrdinalIgnoreCase)
            {
                // English and Scandinavian naming traditions.
                { "valtorra", new NamePool(
                    new[] { "Alfie", "Alexander", "Anders", "Axel", "Benjamin", "Callum", "Charlie", "Daniel", "Elias", "Emil", "Erik", "Frederik", "Harry", "Hugo", "Isak", "James", "Johan", "Liam", "Linus", "Lucas", "Magnus", "Mason", "Matteo", "Noah", "Oliver", "Oscar", "Samuel", "Theo", "William", "Freya", "Aaron", "Adam", "Albert", "Alfred", "Arvid", "August", "Casper", "Christian", "David", "Edvin", "Einar", "Elliot", "Felix", "Filip", "Gabriel", "Gustav", "Henrik", "Jack", "Jakob", "Jesper", "Joel", "Jon", "Karl", "Kasper", "Kristian", "Leon", "Mikkel", "Nils", "Otto", "Philip", "Rasmus", "Robin", "Ruben", "Sebastian", "Sindre", "Stellan", "Stig", "Tobias", "Viktor", "Vincent", "Walter", "Yngve", "Albin", "Aron", "Bastian", "Ebbe", "Hjalmar", "Ludvig", "Malte", "Matias", "Noel", "Vidar", "Wilhelm" },
                    new[] { "Andersen", "Andersson", "Berg", "Berglund", "Björk", "Clarke", "Dahl", "Eriksen", "Foster", "Hansen", "Johansson", "Johnson", "Karlsson", "Larsen", "Lind", "Lindberg", "Lund", "Martin", "Mitchell", "Nielsen", "Olsen", "Pettersson", "Robinson", "Smith", "Svensson", "Taylor", "Thompson", "Walker", "Wilson", "Wright", "Ahlberg", "Anders", "Arvidsson", "Bergström", "Björklund", "Blom", "Borg", "Carlsson", "Dahlberg", "Dahlström", "Ekström", "Engström", "Erlandsson", "Falk", "Forsberg", "Fransson", "Gustafsson", "Hedlund", "Hellström", "Holm", "Holmberg", "Isaksson", "Jansson", "Johannsen", "Jonsson", "Lindgren", "Lindholm", "Lindqvist", "Lindström", "Löfgren", "Lundberg", "Lundqvist", "Magnusson", "Nyström", "Olsson", "Persson", "Sandberg", "Sjöberg", "Sjöström", "Ström", "Sundberg", "Sundström", "Wahlberg", "Westberg", "Åberg", "Öberg", "Östlund" }) },
                // Spanish naming traditions.
                { "castelia", new NamePool(
                    new[] { "Adrian", "Alejandro", "Alvaro", "Andres", "Carlos", "Daniel", "Diego", "Enrique", "Hector", "Hugo", "Iker", "Ivan", "Javier", "Jorge", "Jose", "Juan", "Leo", "Lucas", "Manuel", "Marco", "Mario", "Mateo", "Miguel", "Nicolas", "Pablo", "Rafael", "Sergio", "Thiago", "Victor", "Adrián", "Alberto", "Aleix", "Alfonso", "Angel", "Antonio", "Bruno", "Cesar", "Cristian", "Damian", "Dario", "Eduardo", "Eric", "Esteban", "Fabian", "Fernando", "Francisco", "Gael", "Gonzalo", "Guillermo", "Ismael", "Jaime", "Julian", "Marcos", "Nestor", "Oscar", "Pau", "Ramon", "Raul", "Rodrigo", "Samuel", "Santiago", "Teo", "Unai", "Xavier", "Yeray", "Aitor", "Borja", "Gerard", "Izan", "Nil", "Oriol", "Ruben", "Santi", "Vicente", "Yago", "Iñigo", "Joaquin" },
                    new[] { "Alonso", "Alvarez", "Blanco", "Castillo", "Cortes", "Cruz", "Delgado", "Diaz", "Dominguez", "Fernandez", "Garcia", "Gil", "Gomez", "Gonzalez", "Guerrero", "Hernandez", "Iglesias", "Jimenez", "Lopez", "Martin", "Martinez", "Molina", "Morales", "Moreno", "Navarro", "Ortega", "Perez", "Ramirez", "Ruiz", "Sanchez", "Serrano", "Torres", "Vargas", "Abad", "Acosta", "Aguilar", "Aguirre", "Arias", "Benitez", "Campos", "Cano", "Carrasco", "Castro", "Cabrera", "Cordero", "Crespo", "Duran", "Espinosa", "Esteban", "Fuentes", "Gallardo", "Gallego", "Herrera", "Lorenzo", "Lozano", "Marin", "Mendez", "Moya", "Munoz", "Nunez", "Pascual", "Peña", "Prieto", "Reyes", "Rios", "Santos", "Soler", "Suarez", "Vega", "Velasco", "Vicente", "Vidal", "Zamora", "Pardo", "Roldan", "Marquez", "Calvo", "Ibarra", "Rico", "Soto" }) },
                // German naming traditions.
                { "germinie", new NamePool(
                    new[] { "Adrian", "Alexander", "Andreas", "Anton", "Ben", "Benedikt", "Carl", "Christian", "David", "Elias", "Emil", "Felix", "Finn", "Florian", "Franz", "Hannes", "Jonas", "Julian", "Kai", "Leon", "Lennard", "Lukas", "Maximilian", "Moritz", "Niklas", "Paul", "Philipp", "Simon", "Tobias", "Johannes", "Aaron", "Achim", "Albert", "Armin", "Bastian", "Bruno", "Christoph", "Constantin", "Dennis", "Dominik", "Erik", "Fabian", "Ferdinand", "Gregor", "Hendrik", "Henning", "Jannik", "Jens", "Jochen", "Konrad", "Lars", "Leopold", "Linus", "Lorenz", "Ludwig", "Malte", "Marcel", "Matthias", "Nico", "Oliver", "Oskar", "Rafael", "Rene", "Robert", "Ruben", "Stefan", "Theodor", "Till", "Valentin", "Vincent", "Willi", "Wolfgang", "Xaver", "Yannick", "Julius", "Mats" },
                    new[] { "Bauer", "Becker", "Bergmann", "Brandt", "Braun", "Fischer", "Frank", "Friedrich", "Graf", "Hartmann", "Hoffmann", "Hofmann", "Jäger", "Kaiser", "Keller", "Klein", "Koch", "Krause", "Krüger", "Lange", "Lehmann", "Meyer", "Müller", "Neumann", "Peters", "Richter", "Schäfer", "Schmidt", "Schneider", "Schulz", "Schwarz", "Weber", "Wagner", "Ahrens", "Arnold", "Auer", "Bach", "Bayer", "Berg", "Berger", "Böhm", "Busch", "Dietrich", "Eberhardt", "Engel", "Fink", "Franke", "Günther", "Haase", "Hahn", "Heinrich", "Herrmann", "Hesse", "Jung", "Kaufmann", "Kuhn", "Lorenz", "Maier", "Marx", "Möller", "Pohl", "Reuter", "Roth", "Sauer", "Schubert", "Seidel", "Sommer", "Stein", "Vogel", "Voigt", "Walter", "Werner", "Winkler", "Winter", "Ziegler", "Zimmermann", "Böttcher", "Eckert", "Hennig", "Krämer", "Löffler" }) },
                // Italian and Balkan naming traditions.
                { "marevia", new NamePool(
                    new[] { "Alessandro", "Andrea", "Antonio", "Dario", "Davide", "Edoardo", "Elia", "Enzo", "Fabio", "Filippo", "Gabriele", "Giovanni", "Lorenzo", "Luca", "Marco", "Matteo", "Milan", "Nikola", "Petar", "Stefan", "Sandro", "Viktor", "Alessio", "Bruno", "Damir", "Ivan", "Luka", "Marko", "Mateo", "Tommaso", "Alberto", "Angelo", "Armando", "Carlo", "Domenico", "Emanuele", "Ettore", "Federico", "Francesco", "Giacomo", "Giorgio", "Leonardo", "Massimo", "Nicolo", "Paolo", "Riccardo", "Roberto", "Salvatore", "Samuele", "Simone", "Tiziano", "Valerio", "Adriano", "Boris", "Danilo", "Filip", "Josip", "Kristijan", "Lazar", "Matija", "Mihajlo", "Miroslav", "Nemanja", "Sasa", "Simeon", "Tomas", "Vanja", "Vedran", "Zlatan", "Ante", "Bojan", "Dusan", "Goran", "Maksim", "Ognjen", "Vladimir", "Zoran" },
                    new[] { "Andric", "Bianchi", "Bjelic", "Conti", "Costa", "De Luca", "Ferrari", "Fontana", "Gallo", "Greco", "Ilic", "Jovanovic", "Kovac", "Marin", "Maric", "Markovic", "Milic", "Moretti", "Nikolic", "Pavlovic", "Petrovic", "Popovic", "Rossi", "Russo", "Savic", "Todorov", "Vukovic", "Zoric", "Zupan", "Romano", "Ricci", "Barbieri", "Amato", "Barone", "Bellini", "Benedetti", "Bernardi", "Bruno", "Caruso", "Colombo", "D'Angelo", "De Santis", "Donati", "Esposito", "Farina", "Ferri", "Fiore", "Gatti", "Giordano", "Lombardi", "Longo", "Mancini", "Marchetti", "Marino", "Martini", "Mazza", "Messina", "Monti", "Neri", "Parisi", "Pellegrini", "Rinaldi", "Rizzi", "Serra", "Testa", "Villa", "Vitali", "Antic", "Babic", "Bozic", "Delic", "Djordjevic", "Grbic", "Jankovic", "Knezevic", "Lazic", "Matic", "Obradovic", "Radic", "Stankovic", "Vasic", "Zivkovic" }) },
                // Czech, Polish and Ukrainian naming traditions.
                { "lutavsko", new NamePool(
                    new[] { "Adam", "Aleksander", "Andrej", "Bartosz", "Bohdan", "Danylo", "Filip", "Jakub", "Jan", "Jiří", "Kacper", "Karol", "Krzysztof", "Lukas", "Matej", "Marek", "Mikolaj", "Mykhailo", "Oleksandr", "Pavel", "Petr", "Piotr", "Rostyslav", "Serhii", "Stanislav", "Tomas", "Vasyl", "Viktor", "Wojciech", "Yaroslav", "Artur", "Damian", "Dominik", "Grzegorz", "Hubert", "Igor", "Jacek", "Kamil", "Konrad", "Lukasz", "Maciej", "Marcin", "Oskar", "Patryk", "Rafal", "Szymon", "Tadeusz", "Wiktor", "Yurii", "Artem", "Bogdan", "Dmytro", "Ihor", "Ivan", "Maksym", "Markiyan", "Nazar", "Pavlo", "Roman", "Taras", "Vladyslav", "Volodymyr", "Yevhen", "Zbigniew", "Tomasz", "Sebastian", "Przemyslaw", "Kostiantyn", "Mykola", "Oleksii", "Serhiy", "Vitalii", "Yuriy", "Andrii", "Borys", "Dawid", "Mateusz" },
                    new[] { "Bartoš", "Beneš", "Černý", "Dvořák", "Fiala", "Horák", "Kowalski", "Kozłowski", "Krawczyk", "Král", "Lewandowski", "Lis", "Malinowski", "Mazur", "Melnyk", "Moroz", "Novák", "Nowak", "Pavlenko", "Petrenko", "Pokorný", "Shevchenko", "Shvets", "Sikora", "Sokolov", "Svoboda", "Šimek", "Tkachenko", "Wójcik", "Zieliński", "Koval", "Bondarenko", "Adamczyk", "Baran", "Błaszczyk", "Chmielewski", "Czarnecki", "Duda", "Gajewski", "Grabowski", "Jabłoński", "Jakubowski", "Janik", "Kaczmarek", "Kamiński", "Kania", "Kubiak", "Michalski", "Piotrowski", "Szymański", "Woźniak", "Zając", "Zalewski", "Babić", "Božić", "Đorđević", "Horvat", "Jurić", "Knežević", "Kostić", "Lukić", "Milošević", "Nikolić", "Radić", "Stojanović", "Tadić", "Vuković", "Zorić", "Bondar", "Boyko", "Hnatiuk", "Klymenko", "Kovalchuk", "Kravchenko", "Kushnir", "Lysenko", "Marchenko", "Ponomarenko", "Romaniuk", "Yaremchuk" }) }
            };


        // Large secondary pools keep generated careers varied over many seasons.
        // Compound surnames provide a final natural fallback without numeric suffixes.
        static PlayerNameDatabase()
        {
            Expand("valtorra",
                new[] { "Aksel", "Alvar", "Anthon", "Arne", "Birk", "Bo", "Carl", "Christer", "Dag", "Ebbe", "Edgar", "Eilif", "Eirik", "Eskil", "Folke", "Gunnar", "Halvor", "Hakon", "Ivar", "Jarle", "Joakim", "Kjell", "Lasse", "Leif", "Mads", "Marius", "Melvin", "Morten", "Oskar", "Peder", "Roar", "Runar", "Sigurd", "Soren", "Stian", "Sven", "Tage", "Trygve", "Ulf", "Vidar", "Vilhelm", "Yngvar", "Benny", "Dylan", "Ethan", "Jamie", "Logan", "Nathan", "Ryan", "Tyler", "Cameron", "Declan", "Finley", "Kieran", "Lewis", "Reece", "Scott", "Sean", "Terry", "Tristan" },
                new[] { "Aasen", "Aasland", "Backman", "Bakke", "Bergqvist", "Bjerke", "Bohlin", "Dahlgren", "Eklund", "Eliasson", "Fjell", "Gran", "Hagberg", "Haldorsen", "Hansson", "Haug", "Hedberg", "Helland", "Hjelm", "Holmgren", "Iversen", "Kallstrom", "Karlsen", "Lager", "Lindahl", "Lindgren", "Lundin", "Malm", "Marklund", "Moe", "Norberg", "Nordahl", "Nordin", "Olander", "Rasmussen", "Ronneberg", "Sande", "Soderberg", "Solberg", "Stenberg", "Sundqvist", "Thorsen", "Torgersen", "Vik", "Vikstrom", "Ahlström", "Bäckström", "Bergman", "Holmström", "Nygaard", "Skoglund", "Strand", "Söderström", "Törnqvist", "Wikström", "Öhman", "Östberg", "Lindvall", "Norén" });
            Expand("castelia",
                new[] { "Abel", "Adolfo", "Agustin", "Alejo", "Amador", "Ander", "Arturo", "Baltasar", "Bernardo", "Cayetano", "Dario", "Elias", "Emilio", "Fabio", "Felipe", "Ferran", "Francisco", "Iago", "Ignacio", "Isidro", "Joaquin", "Jon", "Julio", "Lorenzo", "Mateo", "Nicolas", "Ramon", "Tomas", "Valentin", "Vicente", "Adan", "Aurelio", "Benicio", "Cristobal", "Eder", "Eneko", "Gaizka", "Gorka", "Iñaki", "Iñigo", "Leandro", "Luca", "Marti", "Salvador", "Teodoro", "Xabier", "Aimar", "Biel", "Dani", "Enric", "Joan", "Pol", "Roc", "Sergi", "Toni", "Unax", "Aitor", "Brais", "Dario", "Eloy", "Fermin", "Guillem", "Hector", "Ismael", "Jaume", "Llorenç", "Mikel", "Nando", "Oriol", "Pau", "Quique", "Ruben", "Santi", "Unai", "Ximo" },
                new[] { "Aguado", "Alarcon", "Alcazar", "Almeida", "Aranda", "Arellano", "Avila", "Bautista", "Beltran", "Benavides", "Bravo", "Burgos", "Caballero", "Calderon", "Carmona", "Carrillo", "Ceballos", "Cervantes", "Contreras", "Correa", "Cuenca", "Escobar", "Ferrer", "Flores", "Franco", "Gimenez", "Granados", "Hidalgo", "Huerta", "Leon", "Linares", "Luna", "Maldonado", "Manzano", "Medina", "Miranda", "Montes", "Nieto", "Ochoa", "Olivares", "Pena", "Peralta", "Quintana", "Rojas", "Romero", "Rosales", "Salas", "Santana", "Segura", "Soria", "Tapia", "Toledo", "Valencia", "Varela", "Vazquez", "Zaragoza", "Alba", "Benito", "Cabrera", "Carmelo", "Castaño", "Esquivel", "Ledesma", "Márquez", "Montalvo", "Pacheco", "Palacios", "Quesada", "Roldán", "Sepúlveda", "Treviño", "Valdés", "Zambrano" });
            Expand("germinie",
                new[] { "Achim", "Alwin", "Anselm", "Arno", "Bennet", "Bernd", "Caspar", "Clemens", "Dirk", "Eike", "Emanuel", "Falk", "Fiete", "Georg", "Gerrit", "Götz", "Hauke", "Helge", "Hinnerk", "Ingo", "Jasper", "Jost", "Justus", "Kilian", "Klaus", "Knut", "Lennart", "Lothar", "Manuel", "Meinhard", "Ole", "Peer", "Quentin", "Rainer", "Ralf", "Rico", "Sascha", "Thilo", "Torben", "Uwe", "Volker", "Waldemar", "Wenzel", "Wolfram", "Yannik", "Bjarne", "Enno", "Friedemann", "Jörn", "Lutz", "Marten", "Sören", "Thees", "Ansgar", "Bastian", "Carsten", "Detlef", "Eckhard", "Friedrich", "Gerhard", "Hagen", "Jürgen", "Klaus", "Lennard", "Matthias", "Nikolai", "Rüdiger", "Siegfried", "Steffen", "Tjark", "Ulfert", "Wendelin", "Wilhelm" },
                new[] { "Albrecht", "Altmann", "Bachmann", "Bartels", "Bender", "Bergner", "Blum", "Bode", "Böhmer", "Brinkmann", "Degen", "Döring", "Ehlers", "Eichner", "Faber", "Feldmann", "Fröhlich", "Geiger", "Gerlach", "Grote", "Hagedorn", "Heinemann", "Heller", "Herzog", "Hilbert", "Jahn", "Kappel", "Kirchner", "Körner", "Kraus", "Kremer", "Kruse", "Langer", "Lindner", "Lohmann", "Ludwig", "Mack", "Mahnke", "Nagel", "Pfeiffer", "Rademacher", "Reinhardt", "Riedel", "Ritter", "Römer", "Schenk", "Schilling", "Scholz", "Schreiber", "Schröder", "Stark", "Sturm", "Theis", "Ulrich", "Urban", "Vetter", "Wirth", "Wolff", "Ahlers", "Bach", "Behrens", "Boll", "Buschmann", "Damm", "Eckstein", "Fritsch", "Gärtner", "Hanke", "Jürgens", "Klose", "Mertens", "Pohlmann", "Reimann", "Sander", "Schulte", "Wegner" });
            Expand("marevia",
                new[] { "Aldo", "Alen", "Andrija", "Antonin", "Branimir", "Damjan", "Dino", "Dragan", "Emir", "Fran", "Frane", "Hrvoje", "Ivano", "Jure", "Lovro", "Mate", "Matija", "Mirko", "Niko", "Roko", "Toni", "Vito", "Zvonimir", "Benedetto", "Ciro", "Claudio", "Corrado", "Daniele", "Edo", "Elio", "Fabiano", "Gino", "Leone", "Luciano", "Manfredo", "Massimiliano", "Michele", "Orlando", "Piero", "Renato", "Rocco", "Silvio", "Taddeo", "Umberto", "Zeno", "Davor", "Gojko", "Ilija", "Mladen", "Srdjan", "Zeljko", "Alvise", "Cesare", "Dario", "Ettore", "Flavio", "Giorgio", "Loris", "Niccolo", "Pierluigi", "Ruggero", "Saverio", "Tiziano", "Vanni", "Ante", "Borna", "Domagoj", "Josip", "Kresimir", "Matej", "Stipe", "Tin", "Vjekoslav" },
                new[] { "Abate", "Albanese", "Alfieri", "Antonelli", "Bellomo", "Benedetti", "Bergamaschi", "Bianco", "Bonetti", "Borrelli", "Calabrese", "Caputo", "Carbone", "Cattaneo", "Cavalli", "Coppola", "De Angelis", "De Rosa", "Fabbri", "Fazio", "Ferretti", "Fiorentino", "Galli", "Gentile", "Lombardo", "Lupo", "Mancuso", "Marchesi", "Mauri", "Morelli", "Napolitano", "Orlando", "Pace", "Palmieri", "Pellegrino", "Rizzo", "Sanna", "Santoro", "Sartori", "Valentini", "Ventura", "Vitale", "Bogdanovic", "Cvetkovic", "Dimitrov", "Jankovic", "Knezevic", "Lazarevic", "Milosevic", "Radovanovic", "Stojkovic", "Vukasinovic", "Kralj", "Peric", "Simic", "Tomic", "Baldini", "Bellini", "Bertoni", "Brambilla", "Cappelli", "D'Amico", "De Marchi", "Ferraro", "Ghezzi", "Lazzari", "Mazza", "Parodi", "Piras", "Sala", "Zanetti" });
            Expand("lutavsko",
                new[] { "Ales", "Aleš", "Błażej", "Cezary", "Czeslaw", "Dalibor", "Frantisek", "Hynek", "Janek", "Jaromir", "Jiri", "Karel", "Kazimierz", "Ladislav", "Lech", "Lubomir", "Milos", "Ondrej", "Radek", "Radoslaw", "Slawomir", "Václav", "Wieslaw", "Witold", "Zdenek", "Zdeněk", "Andriy", "Bohuslav", "Hryhoriy", "Kyrylo", "Leonid", "Oleh", "Petro", "Ruslan", "Stepan", "Vadym", "Yurko", "Zorian", "Bartos", "Cyril", "Eryk", "Kornel", "Lucjan", "Maks", "Mieszko", "Przemek", "Tymon", "Boleslaw", "Branislav", "Ctibor", "Darek", "Jaroslav", "Kazik", "Lubos", "Marek", "Milan", "Radim", "Rostislav", "Svatopluk", "Vitek", "Waclaw", "Zbigniew", "Ziemowit", "Bohumil", "Borys", "Czesiek", "Igor", "Maksym", "Mykola", "Nazar", "Taras", "Vladyslav", "Yevhen" },
                new[] { "Antos", "Banas", "Bednar", "Bielak", "Borek", "Brzezinski", "Chovanec", "Cieslak", "Cwik", "Drabik", "Fedorov", "Filipowicz", "Gorski", "Holub", "Jankowski", "Kaczor", "Kalinowski", "Kopecky", "Kowalczyk", "Kralik", "Kruk", "Kucera", "Kurek", "Lesniak", "Maj", "Makowski", "Michalik", "Mlynar", "Mucha", "Olejniczak", "Pawlak", "Piekarski", "Polak", "Przybylski", "Rogowski", "Sawicki", "Sikorski", "Sobczak", "Stach", "Szczepanski", "Urbanek", "Wasilewski", "Wieczorek", "Wojciechowski", "Zaremba", "Zawadzki", "Zielonka", "Zuk", "Berezovskyi", "Havryliuk", "Karpov", "Kozak", "Kravets", "Kryvtsov", "Maksymenko", "Onyshchenko", "Polishchuk", "Savchenko", "Tymoshenko", "Bartoszewski", "Bielinski", "Czarnecki", "Dabrowski", "Gajda", "Jablonski", "Kowal", "Kozlowski", "Lisowski", "Mazurek", "Nowicki", "Piatek", "Sikora", "Walczak", "Wrobel" });
        }

        private static void Expand(string countryId, string[] firstNames, string[] lastNames)
        {
            NamePool pool = Pools[countryId];
            pool.FirstNames = AppendUnique(pool.FirstNames, firstNames);
            pool.LastNames = AppendUnique(pool.LastNames, lastNames);
        }

        private static string[] AppendUnique(string[] original, string[] additions)
        {
            var seen = new HashSet<string>(original, StringComparer.OrdinalIgnoreCase);
            var result = new List<string>(original);
            foreach (string value in additions)
                if (!string.IsNullOrWhiteSpace(value) && seen.Add(value.Trim()))
                    result.Add(value.Trim());
            return result.ToArray();
        }

        public static string CreateUniqueName(Random random, string countryId, HashSet<string> usedNames)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (usedNames == null) throw new ArgumentNullException(nameof(usedNames));
            NamePool pool;
            if (string.IsNullOrWhiteSpace(countryId) || !Pools.TryGetValue(countryId, out pool))
                throw new ArgumentException("A supported country id is required for player name generation.", nameof(countryId));
            for (int attempt = 0; attempt < 32; attempt++)
            {
                string candidate = pool.FirstNames[random.Next(pool.FirstNames.Length)] + " " +
                    pool.LastNames[random.Next(pool.LastNames.Length)];
                if (usedNames.Add(candidate)) return candidate;
            }

            // Resolve a collision by searching the full pool before adding an artificial number.
            int firstStart = random.Next(pool.FirstNames.Length);
            int lastStart = random.Next(pool.LastNames.Length);
            for (int firstOffset = 0; firstOffset < pool.FirstNames.Length; firstOffset++)
            {
                string first = pool.FirstNames[(firstStart + firstOffset) % pool.FirstNames.Length];
                for (int lastOffset = 0; lastOffset < pool.LastNames.Length; lastOffset++)
                {
                    string candidate = first + " " +
                        pool.LastNames[(lastStart + lastOffset) % pool.LastNames.Length];
                    if (usedNames.Add(candidate)) return candidate;
                }
            }

            // If all simple first/last pairs are used, use a plausible compound surname.
            // This keeps names human-readable and never appends artificial player numbers.
            for (int firstOffset = 0; firstOffset < pool.FirstNames.Length; firstOffset++)
            {
                string first = pool.FirstNames[(firstStart + firstOffset) % pool.FirstNames.Length];
                for (int lastAOffset = 0; lastAOffset < pool.LastNames.Length; lastAOffset++)
                {
                    string lastA = pool.LastNames[(lastStart + lastAOffset) % pool.LastNames.Length];
                    for (int lastBOffset = 0; lastBOffset < pool.LastNames.Length; lastBOffset++)
                    {
                        if (lastAOffset == lastBOffset) continue;
                        string candidate = first + " " + lastA + "-" +
                            pool.LastNames[(lastStart + lastBOffset) % pool.LastNames.Length];
                        if (usedNames.Add(candidate)) return candidate;
                    }
                }
            }

            throw new InvalidOperationException("The expanded player name catalogue has been exhausted.");
        }
    }
}