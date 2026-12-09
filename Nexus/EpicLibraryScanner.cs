using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Nexus
{
    // Un jeu trouvé dans la bibliothèque Epic Games
    public class EpicGameInfo
    {
        public string AppName { get; set; } = "";
        public string Name { get; set; } = "";
        public string LaunchUrl { get; set; } = "";
        public string InstallFolder { get; set; } = "";
    }

    // Détecte les jeux Epic Games installés sur le PC
    public static class EpicLibraryScanner
    {
        // Le launcher Epic enregistre un fichier .item par jeu installé ici :
        // C:\ProgramData\Epic\EpicGamesLauncher\Data\Manifests
        private static string ManifestsFolder =>
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "Epic", "EpicGamesLauncher", "Data", "Manifests");

        public static bool IsEpicInstalled() => Directory.Exists(ManifestsFolder);

        public static List<EpicGameInfo> GetInstalledGames()
        {
            List<EpicGameInfo> result = new List<EpicGameInfo>();

            if (!IsEpicInstalled())
                return result;

            foreach (string file in Directory.GetFiles(ManifestsFolder, "*.item"))
            {
                try
                {
                    using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(file));
                    JsonElement root = doc.RootElement;

                    string name = GetString(root, "DisplayName");
                    string appName = GetString(root, "AppName");
                    string catalogNamespace = GetString(root, "CatalogNamespace");
                    string catalogItemId = GetString(root, "CatalogItemId");
                    string mainGame = GetString(root, "MainGameAppName");

                    if (name == "" || appName == "")
                        continue;

                    // Les DLC ont leur propre fichier : on garde seulement le jeu principal
                    if (mainGame != "" && mainGame != appName)
                        continue;

                    // Installation pas terminée
                    if (root.TryGetProperty("bIsIncompleteInstall", out JsonElement incomplete) &&
                        incomplete.ValueKind == JsonValueKind.True)
                        continue;

                    // On ignore ce qui n'est pas un jeu (ex : Unreal Engine)
                    if (!IsGame(root))
                        continue;

                    // Lien qui demande au launcher Epic de lancer le jeu
                    string launchUrl =
                        "com.epicgames.launcher://apps/"
                        + Uri.EscapeDataString(catalogNamespace) + "%3A"
                        + Uri.EscapeDataString(catalogItemId) + "%3A"
                        + Uri.EscapeDataString(appName)
                        + "?action=launch&silent=true";

                    result.Add(new EpicGameInfo
                    {
                        AppName = appName,
                        Name = name,
                        LaunchUrl = launchUrl,
                        InstallFolder = GetString(root, "InstallLocation")
                    });
                }
                catch
                {
                    // Fichier illisible : on passe au suivant
                }
            }

            result.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
            return result;
        }

        private static bool IsGame(JsonElement root)
        {
            if (!root.TryGetProperty("AppCategories", out JsonElement categories) ||
                categories.ValueKind != JsonValueKind.Array)
                return true;

            foreach (JsonElement category in categories.EnumerateArray())
            {
                if (string.Equals(category.GetString(), "games", StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static string GetString(JsonElement root, string property)
        {
            return root.TryGetProperty(property, out JsonElement value) &&
                   value.ValueKind == JsonValueKind.String
                ? value.GetString() ?? ""
                : "";
        }
    }
}
