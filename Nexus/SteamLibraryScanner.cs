using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Nexus
{
    // Un jeu trouvé dans la bibliothèque Steam
    public class SteamGameInfo
    {
        public string AppId { get; set; } = "";
        public string Name { get; set; } = "";
        public string InstallFolder { get; set; } = "";
    }

    // Détecte les jeux Steam installés sur le PC
    public static class SteamLibraryScanner
    {
        private static readonly HttpClient httpClient = new HttpClient();

        // Outils Steam qui ne sont pas des jeux
        private static readonly string[] ignoredNames =
        {
            "Steamworks Common Redistributables",
            "Steam Linux Runtime",
            "Proton",
            "SteamVR"
        };

        // TROUVER LE DOSSIER DE STEAM
        public static string? FindSteamFolder()
        {
            try
            {
                // Steam enregistre son emplacement dans le registre Windows
                string? path = Registry.CurrentUser
                    .OpenSubKey(@"Software\Valve\Steam")?
                    .GetValue("SteamPath") as string;

                if (string.IsNullOrWhiteSpace(path))
                {
                    path = Registry.LocalMachine
                        .OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam")?
                        .GetValue("InstallPath") as string;
                }

                if (!string.IsNullOrWhiteSpace(path))
                {
                    path = Path.GetFullPath(path);

                    if (Directory.Exists(path))
                        return path;
                }
            }
            catch
            {
            }

            string defaultPath = @"C:\Program Files (x86)\Steam";
            return Directory.Exists(defaultPath) ? defaultPath : null;
        }

        // LISTER LES JEUX INSTALLES
        public static List<SteamGameInfo> GetInstalledGames()
        {
            List<SteamGameInfo> result = new List<SteamGameInfo>();

            string? steamFolder = FindSteamFolder();

            if (steamFolder == null)
                return result;

            foreach (string library in GetLibraryFolders(steamFolder))
            {
                string steamApps = Path.Combine(library, "steamapps");

                if (!Directory.Exists(steamApps))
                    continue;

                // Chaque jeu installé a un fichier appmanifest_XXXX.acf
                foreach (string manifest in Directory.GetFiles(steamApps, "appmanifest_*.acf"))
                {
                    try
                    {
                        string content = File.ReadAllText(manifest);

                        string appId = ReadValue(content, "appid");
                        string name = ReadValue(content, "name");
                        string installDir = ReadValue(content, "installdir");

                        if (appId == "" || name == "")
                            continue;

                        if (IsIgnored(appId, name))
                            continue;

                        // StateFlags 4 = jeu complètement installé
                        string flags = ReadValue(content, "StateFlags");
                        if (int.TryParse(flags, out int state) && (state & 4) == 0)
                            continue;

                        result.Add(new SteamGameInfo
                        {
                            AppId = appId,
                            Name = name,
                            InstallFolder = Path.Combine(steamApps, "common", installDir)
                        });
                    }
                    catch
                    {
                        // Fichier illisible : on passe au suivant
                    }
                }
            }

            result.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
            return result;
        }

        // TELECHARGER LA JAQUETTE OFFICIELLE STEAM (pas besoin de clé API)
        public static async Task<string?> DownloadSteamCoverAsync(string appId)
        {
            string[] urls =
            {
                $"https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/{appId}/library_600x900.jpg",
                $"https://cdn.cloudflare.steamstatic.com/steam/apps/{appId}/library_600x900.jpg"
            };

            foreach (string url in urls)
            {
                try
                {
                    byte[] imageBytes = await httpClient.GetByteArrayAsync(url);

                    if (imageBytes.Length == 0)
                        continue;

                    return await SaveCoverAsync(imageBytes, "steam_" + appId);
                }
                catch
                {
                    // Image absente sur ce serveur : on essaie le suivant
                }
            }

            return null;
        }

        // ENREGISTRER UNE JAQUETTE dans AppData\Local\Nexus\covers
        public static async Task<string> SaveCoverAsync(byte[] imageBytes, string fileName)
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Nexus",
                "covers");

            Directory.CreateDirectory(folder);

            string filePath = Path.Combine(folder, fileName + ".jpg");

            try
            {
                await File.WriteAllBytesAsync(filePath, imageBytes);
            }
            catch (IOException)
            {
                // L'ancienne image est encore affichée (fichier bloqué) : on en crée une nouvelle
                filePath = Path.Combine(folder, fileName + "_" + DateTime.Now.Ticks + ".jpg");
                await File.WriteAllBytesAsync(filePath, imageBytes);
            }

            return filePath;
        }

        // Steam peut avoir plusieurs bibliothèques (ex : C:\ et D:\)
        private static List<string> GetLibraryFolders(string steamFolder)
        {
            List<string> libraries = new List<string> { steamFolder };

            string vdfPath = Path.Combine(steamFolder, "steamapps", "libraryfolders.vdf");

            if (!File.Exists(vdfPath))
                return libraries;

            try
            {
                string content = File.ReadAllText(vdfPath);

                foreach (Match match in Regex.Matches(content, "\"path\"\\s+\"(.+?)\""))
                {
                    string library = match.Groups[1].Value.Replace(@"\\", @"\");

                    if (Directory.Exists(library) &&
                        !libraries.Exists(l => string.Equals(
                            Path.GetFullPath(l).TrimEnd('\\'),
                            Path.GetFullPath(library).TrimEnd('\\'),
                            StringComparison.OrdinalIgnoreCase)))
                    {
                        libraries.Add(library);
                    }
                }
            }
            catch
            {
            }

            return libraries;
        }

        // Lit une valeur du type   "name"    "Counter-Strike 2"
        private static string ReadValue(string content, string key)
        {
            Match match = Regex.Match(
                content,
                "\"" + key + "\"\\s+\"(.*?)\"",
                RegexOptions.IgnoreCase);

            return match.Success ? match.Groups[1].Value : "";
        }

        private static bool IsIgnored(string appId, string name)
        {
            if (appId == "228980")
                return true;

            foreach (string ignored in ignoredNames)
            {
                if (name.StartsWith(ignored, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }
    }
}
