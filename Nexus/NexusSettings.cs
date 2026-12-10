using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Nexus
{
    public class NexusSettings
    {
        public string SteamGridDBApiKey { get; set; } = "";
        public string Theme { get; set; } = "Violet";
        public string SortMode { get; set; } = "name";
        public bool ApiKeyPromptDismissed { get; set; }      // "Plus tard" cliqué au démarrage
        public bool AutoImportOnStartup { get; set; } = true; // chercher les nouveaux jeux à l'ouverture
        public bool DownloadCoversOnline { get; set; } = true; // jaquettes depuis Steam / SteamGridDB

        // Jeux importés puis supprimés par l'utilisateur : on ne les réimporte plus
        // (ex : "steam:730", "epic:Fortnite", "riot:valorant")
        public List<string> IgnoredGameIds { get; set; } = new List<string>();

        private static string SettingsPath =>
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Nexus",
                "settings.json"
            );

        public static NexusSettings Load()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    return JsonSerializer.Deserialize<NexusSettings>(
                        File.ReadAllText(SettingsPath)
                    ) ?? new NexusSettings();
                }
            }
            catch
            {
            }

            return new NexusSettings();
        }

        public void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);

            File.WriteAllText(
                SettingsPath,
                JsonSerializer.Serialize(this, new JsonSerializerOptions
                {
                    WriteIndented = true
                })
            );
        }
    }
}