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
                    new[] { "Adrian", "Alejandro", "Alvaro", "Andres", "Carlos", "Daniel", "Diego", "Enrique", "Hector", "Hugo", "Iker", "Ivan", "Javier", "Jorge", "Jose", "Juan", "Leo", "Lucas", "Manuel", "Marco", "Mario", "Mateo", "Miguel", "Nicolas", "Pablo", "Rafael", "Sergio", "Thiago", "Victor", "Adrián", "Alberto", "Aleix", "Alfonso", "Angel", "Antonio", "Bruno", "Cesar", "Cristian", "Damian", "Dario", "Eduardo", "Eric", "Esteban", "Fabian", "Fernando", "Francisco", "Gael", "Gonzalo", "Guillermo", "Hugo", "Ismael", "Jaime", "Julian", "Leo", "Marcos", "Mateo", "Nestor", "Oscar", "Pau", "Ramon", "Raul", "Rodrigo", "Samuel", "Santiago", "Teo", "Unai", "Xavier", "Yeray", "Aitor", "Borja", "Gerard", "Izan", "Nil", "Oriol", "Ruben", "Santi", "Thiago", "Vicente", "Yago", "Iñigo", "Joaquin", "Manuel" },
                    new[] { "Alonso", "Alvarez", "Blanco", "Castillo", "Cortes", "Cruz", "Delgado", "Diaz", "Dominguez", "Fernandez", "Garcia", "Gil", "Gomez", "Gonzalez", "Guerrero", "Hernandez", "Iglesias", "Jimenez", "Lopez", "Martin", "Martinez", "Molina", "Morales", "Moreno", "Navarro", "Ortega", "Perez", "Ramirez", "Ruiz", "Sanchez", "Serrano", "Torres", "Vargas", "Abad", "Acosta", "Aguilar", "Aguirre", "Alonso", "Arias", "Benitez", "Campos", "Cano", "Carrasco", "Castro", "Cabrera", "Cordero", "Crespo", "Duran", "Espinosa", "Esteban", "Fuentes", "Gallardo", "Gallego", "Herrera", "Lorenzo", "Lozano", "Marin", "Mendez", "Moya", "Munoz", "Nunez", "Pascual", "Peña", "Prieto", "Reyes", "Rios", "Santos", "Soler", "Suarez", "Vega", "Velasco", "Vicente", "Vidal", "Zamora", "Pardo", "Roldan", "Marquez", "Calvo", "Ibarra", "Rico", "Soto" }) },
                // German naming traditions.
                { "germinie", new NamePool(
                    new[] { "Adrian", "Alexander", "Andreas", "Anton", "Ben", "Benedikt", "Carl", "Christian", "David", "Elias", "Emil", "Felix", "Finn", "Florian", "Franz", "Hannes", "Jonas", "Julian", "Kai", "Leon", "Lennard", "Lukas", "Maximilian", "Moritz", "Niklas", "Paul", "Philipp", "Simon", "Tobias", "Johannes", "Aaron", "Achim", "Adrian", "Albert", "Armin", "Bastian", "Bruno", "Christoph", "Constantin", "Dennis", "Dominik", "Erik", "Fabian", "Ferdinand", "Gregor", "Hendrik", "Henning", "Jannik", "Jens", "Jochen", "Kai", "Konrad", "Lars", "Leopold", "Linus", "Lorenz", "Ludwig", "Malte", "Marcel", "Matthias", "Nico", "Oliver", "Oskar", "Rafael", "Rene", "Robert", "Ruben", "Stefan", "Theodor", "Till", "Valentin", "Vincent", "Willi", "Wolfgang", "Xaver", "Yannick", "Julius", "Mats", "Niklas", "Paul" },
                    new[] { "Bauer", "Becker", "Bergmann", "Brandt", "Braun", "Fischer", "Frank", "Friedrich", "Graf", "Hartmann", "Hoffmann", "Hofmann", "Jäger", "Kaiser", "Keller", "Klein", "Koch", "Krause", "Krüger", "Lange", "Lehmann", "Meyer", "Müller", "Neumann", "Peters", "Richter", "Schäfer", "Schmidt", "Schneider", "Schulz", "Schwarz", "Weber", "Wagner", "Ahrens", "Arnold", "Auer", "Bach", "Bayer", "Berg", "Berger", "Böhm", "Busch", "Dietrich", "Eberhardt", "Engel", "Fink", "Franke", "Günther", "Haase", "Hahn", "Heinrich", "Herrmann", "Hesse", "Jung", "Kaufmann", "Kuhn", "Lorenz", "Maier", "Marx", "Möller", "Pohl", "Reuter", "Roth", "Sauer", "Schubert", "Seidel", "Sommer", "Stein", "Vogel", "Voigt", "Walter", "Werner", "Winkler", "Winter", "Ziegler", "Zimmermann", "Böttcher", "Eckert", "Hennig", "Krämer", "Löffler" }) },
                // Italian and Balkan naming traditions.
                { "marevia", new NamePool(
                    new[] { "Alessandro", "Andrea", "Antonio", "Dario", "Davide", "Edoardo", "Elia", "Enzo", "Fabio", "Filippo", "Gabriele", "Giovanni", "Lorenzo", "Luca", "Marco", "Matteo", "Milan", "Nikola", "Petar", "Stefan", "Sandro", "Viktor", "Alessio", "Bruno", "Damir", "Ivan", "Luka", "Marko", "Mateo", "Tommaso", "Alberto", "Alessio", "Angelo", "Armando", "Carlo", "Domenico", "Emanuele", "Ettore", "Federico", "Francesco", "Giacomo", "Giorgio", "Leonardo", "Lorenzo", "Massimo", "Nicolo", "Paolo", "Riccardo", "Roberto", "Salvatore", "Samuele", "Simone", "Tiziano", "Valerio", "Adriano", "Boris", "Danilo", "Filip", "Josip", "Kristijan", "Lazar", "Luka", "Matija", "Mihajlo", "Miroslav", "Nemanja", "Sasa", "Simeon", "Tomas", "Vanja", "Vedran", "Zlatan", "Ante", "Bojan", "Dusan", "Goran", "Maksim", "Ognjen", "Vladimir", "Zoran" },
                    new[] { "Andric", "Bianchi", "Bjelic", "Conti", "Costa", "De Luca", "Ferrari", "Fontana", "Gallo", "Greco", "Ilic", "Jovanovic", "Kovac", "Marin", "Maric", "Markovic", "Milic", "Moretti", "Nikolic", "Pavlovic", "Petrovic", "Popovic", "Rossi", "Russo", "Savic", "Todorov", "Vukovic", "Zoric", "Zupan", "Romano", "Ricci", "Barbieri", "Amato", "Barone", "Bellini", "Benedetti", "Bernardi", "Bruno", "Caruso", "Colombo", "D'Angelo", "De Santis", "Donati", "Esposito", "Farina", "Ferri", "Fiore", "Gatti", "Giordano", "Lombardi", "Longo", "Mancini", "Marchetti", "Marino", "Martini", "Mazza", "Messina", "Monti", "Neri", "Parisi", "Pellegrini", "Rinaldi", "Rizzi", "Serra", "Testa", "Villa", "Vitali", "Antic", "Babic", "Bozic", "Delic", "Djordjevic", "Grbic", "Jankovic", "Knezevic", "Lazic", "Matic", "Obradovic", "Radic", "Stankovic", "Vasic", "Zivkovic" }) },
                // Czech, Polish and Ukrainian naming traditions.
                { "lutavsko", new NamePool(
                    new[] { "Adam", "Aleksander", "Andrej", "Bartosz", "Bohdan", "Danylo", "Filip", "Jakub", "Jan", "Jiří", "Kacper", "Karol", "Krzysztof", "Lukas", "Matej", "Marek", "Mikolaj", "Mykhailo", "Oleksandr", "Pavel", "Petr", "Piotr", "Rostyslav", "Serhii", "Stanislav", "Tomas", "Vasyl", "Viktor", "Wojciech", "Yaroslav", "Artur", "Bartosz", "Damian", "Dominik", "Grzegorz", "Hubert", "Igor", "Jacek", "Kamil", "Konrad", "Lukasz", "Maciej", "Marcin", "Mikolaj", "Oskar", "Patryk", "Rafal", "Szymon", "Tadeusz", "Wiktor", "Yurii", "Artem", "Bogdan", "Dmytro", "Ihor", "Ivan", "Maksym", "Markiyan", "Nazar", "Pavlo", "Roman", "Taras", "Vladyslav", "Volodymyr", "Yevhen", "Zbigniew", "Marek", "Tomasz", "Sebastian", "Przemyslaw", "Kostiantyn", "Mykola", "Oleksii", "Serhiy", "Vasyl", "Vitalii", "Yuriy", "Andrii", "Borys", "Dawid", "Mateusz" },
                    new[] { "Bartoš", "Beneš", "Černý", "Dvořák", "Fiala", "Horák", "Kowalski", "Kozłowski", "Krawczyk", "Král", "Lewandowski", "Lis", "Malinowski", "Mazur", "Melnyk", "Moroz", "Novák", "Nowak", "Pavlenko", "Petrenko", "Pokorný", "Shevchenko", "Shvets", "Sikora", "Sokolov", "Svoboda", "Šimek", "Tkachenko", "Wójcik", "Zieliński", "Koval", "Bondarenko", "Adamczyk", "Baran", "Błaszczyk", "Chmielewski", "Czarnecki", "Duda", "Gajewski", "Grabowski", "Jabłoński", "Jakubowski", "Janik", "Kaczmarek", "Kamiński", "Kania", "Kubiak", "Michalski", "Piotrowski", "Szymański", "Woźniak", "Zając", "Zalewski", "Babić", "Božić", "Đorđević", "Horvat", "Jurić", "Knežević", "Kostić", "Lukić", "Milošević", "Nikolić", "Radić", "Stojanović", "Tadić", "Vuković", "Zorić", "Bondar", "Boyko", "Hnatiuk", "Klymenko", "Kovalchuk", "Kravchenko", "Kushnir", "Lysenko", "Marchenko", "Ponomarenko", "Romaniuk", "Tkachenko", "Yaremchuk" }) }
            };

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

            string fallback = pool.FirstNames[firstStart] + " " + pool.LastNames[lastStart];
            int suffix = 2;
            while (!usedNames.Add(fallback + " " + suffix)) suffix++;
            return fallback + " " + suffix;
        }
    }
}