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
                    new[] { "Alfie", "Alexander", "Anders", "Axel", "Benjamin", "Callum", "Charlie", "Daniel", "Elias", "Emil", "Erik", "Frederik", "Harry", "Hugo", "Isak", "James", "Johan", "Liam", "Linus", "Lucas", "Magnus", "Mason", "Matteo", "Noah", "Oliver", "Oscar", "Samuel", "Theo", "William", "Freya" },
                    new[] { "Andersen", "Andersson", "Berg", "Berglund", "Björk", "Clarke", "Dahl", "Eriksen", "Foster", "Hansen", "Johansson", "Johnson", "Karlsson", "Larsen", "Lind", "Lindberg", "Lund", "Martin", "Mitchell", "Nielsen", "Olsen", "Pettersson", "Robinson", "Smith", "Svensson", "Taylor", "Thompson", "Walker", "Wilson", "Wright" }) },
                // Spanish naming traditions.
                { "castelia", new NamePool(
                    new[] { "Adrian", "Alejandro", "Alvaro", "Andres", "Carlos", "Daniel", "Diego", "Enrique", "Hector", "Hugo", "Iker", "Ivan", "Javier", "Jorge", "Jose", "Juan", "Leo", "Lucas", "Manuel", "Marco", "Mario", "Mateo", "Miguel", "Nicolas", "Pablo", "Rafael", "Sergio", "Thiago", "Victor", "Adrián" },
                    new[] { "Alonso", "Alvarez", "Blanco", "Castillo", "Cortes", "Cruz", "Delgado", "Diaz", "Dominguez", "Fernandez", "Garcia", "Gil", "Gomez", "Gonzalez", "Guerrero", "Hernandez", "Iglesias", "Jimenez", "Lopez", "Martin", "Martinez", "Molina", "Morales", "Moreno", "Navarro", "Ortega", "Perez", "Ramirez", "Ruiz", "Sanchez", "Serrano", "Torres", "Vargas" }) },
                // German naming traditions.
                { "germinie", new NamePool(
                    new[] { "Adrian", "Alexander", "Andreas", "Anton", "Ben", "Benedikt", "Carl", "Christian", "David", "Elias", "Emil", "Felix", "Finn", "Florian", "Franz", "Hannes", "Jonas", "Julian", "Kai", "Leon", "Lennard", "Lukas", "Maximilian", "Moritz", "Niklas", "Paul", "Philipp", "Simon", "Tobias", "Johannes" },
                    new[] { "Bauer", "Becker", "Bergmann", "Brandt", "Braun", "Fischer", "Frank", "Friedrich", "Graf", "Hartmann", "Hoffmann", "Hofmann", "Jäger", "Kaiser", "Keller", "Klein", "Koch", "Krause", "Krüger", "Lange", "Lehmann", "Meyer", "Müller", "Neumann", "Peters", "Richter", "Schäfer", "Schmidt", "Schneider", "Schulz", "Schwarz", "Weber", "Wagner" }) },
                // Italian and Balkan naming traditions.
                { "marevia", new NamePool(
                    new[] { "Alessandro", "Andrea", "Antonio", "Dario", "Davide", "Edoardo", "Elia", "Enzo", "Fabio", "Filippo", "Gabriele", "Giovanni", "Lorenzo", "Luca", "Marco", "Matteo", "Milan", "Nikola", "Petar", "Stefan", "Sandro", "Viktor", "Alessio", "Bruno", "Damir", "Ivan", "Luka", "Marko", "Mateo", "Tommaso" },
                    new[] { "Andric", "Bianchi", "Bjelic", "Conti", "Costa", "De Luca", "Ferrari", "Fontana", "Gallo", "Greco", "Ilic", "Jovanovic", "Kovac", "Marin", "Maric", "Markovic", "Milic", "Moretti", "Nikolic", "Pavlovic", "Petrovic", "Popovic", "Rossi", "Russo", "Savic", "Todorov", "Vukovic", "Zoric", "Zupan", "Romano", "Ricci", "Barbieri" }) },
                // Czech, Polish and Ukrainian naming traditions.
                { "lutavsko", new NamePool(
                    new[] { "Adam", "Aleksander", "Andrej", "Bartosz", "Bohdan", "Danylo", "Filip", "Jakub", "Jan", "Jiří", "Kacper", "Karol", "Krzysztof", "Lukas", "Matej", "Marek", "Mikolaj", "Mykhailo", "Oleksandr", "Pavel", "Petr", "Piotr", "Rostyslav", "Serhii", "Stanislav", "Tomas", "Vasyl", "Viktor", "Wojciech", "Yaroslav" },
                    new[] { "Bartoš", "Beneš", "Černý", "Dvořák", "Fiala", "Horák", "Kowalski", "Kozłowski", "Krawczyk", "Král", "Lewandowski", "Lis", "Malinowski", "Mazur", "Melnyk", "Moroz", "Novák", "Nowak", "Pavlenko", "Petrenko", "Pokorný", "Shevchenko", "Shvets", "Sikora", "Sokolov", "Svoboda", "Šimek", "Tkachenko", "Wójcik", "Zieliński", "Koval", "Bondarenko" }) }
            };

        public static string CreateUniqueName(Random random, string countryId, HashSet<string> usedNames)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (usedNames == null) throw new ArgumentNullException(nameof(usedNames));
            NamePool pool;
            if (string.IsNullOrWhiteSpace(countryId) || !Pools.TryGetValue(countryId, out pool))
                throw new ArgumentException("A supported country id is required for player name generation.", nameof(countryId));
            string candidate = pool.FirstNames[random.Next(pool.FirstNames.Length)] + " " +
                pool.LastNames[random.Next(pool.LastNames.Length)];
            if (usedNames.Add(candidate)) return candidate;
            int suffix = 2;
            while (!usedNames.Add(candidate + " " + suffix)) suffix++;
            return candidate + " " + suffix;
        }
    }
}