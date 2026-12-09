namespace Nexus
{
    // Liste des plateformes utilisée partout dans Nexus
    // (menu de gauche, ajout d'un jeu, modification d'un jeu)
    public static class Platforms
    {
        public static readonly string[] All =
        {
            "Steam",
            "Epic Games",
            "Ubisoft Connect",
            "EA",
            "Xbox",
            "Battle.net",
            "GOG",
            "Rockstar Games",
            "Riot Games",
            "Amazon Games",
            "Autre"
        };

        // Un jeu dont la plateforme n'est pas dans la liste est rangé dans "Autre"
        public static string Normalize(string? platform)
        {
            foreach (string p in All)
            {
                if (string.Equals(p, platform, System.StringComparison.OrdinalIgnoreCase))
                    return p;
            }

            return "Autre";
        }
    }
}
