using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Nexus
{
    // Un jeu trouvé chez un autre launcher que Steam / Epic
    public class DetectedGame
    {
        public string Id { get; set; } = "";            // identifiant unique, ex : "gog:1207658924"
        public string Name { get; set; } = "";
        public string Platform { get; set; } = "";
        public string Path { get; set; } = "";          // .exe ou lien de lancement
        public string Arguments { get; set; } = "";     // arguments éventuels (Riot, GOG)
        public string InstallFolder { get; set; } = "";
    }

    // Détecte les jeux de GOG, Ubisoft Connect, EA, Battle.net, Riot, Rockstar, Amazon et Xbox
    public static class LauncherScanner
    {
        // JOURNAL : ce que le scan a trouvé, enregistré dans AppData\Local\Nexus\scan-log.txt
        private static readonly StringBuilder log = new StringBuilder();

        public static string LogPath =>
            System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Nexus", "scan-log.txt");

        public static void Log(string line)
        {
            lock (log)
                log.AppendLine(line);
        }

        public static void SaveLog()
        {
            try
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(LogPath)!);
                lock (log)
                    File.WriteAllText(LogPath, log.ToString());
            }
            catch
            {
            }
        }

        // Une entrée de "Programmes et fonctionnalités" de Windows
        private class UninstallEntry
        {
            public string KeyName = "";
            public string DisplayName = "";
            public string Publisher = "";
            public string InstallLocation = "";
            public string UninstallString = "";
        }

        /// <param name="excludedFolders">dossiers déjà connus (jeux Steam, Epic, déjà dans Nexus)</param>
        public static List<DetectedGame> ScanAll(IEnumerable<string> excludedFolders)
        {
            lock (log)
                log.Clear();

            Log("=== Scan GameNest du " + DateTime.Now + " ===");

            List<DetectedGame> found = new List<DetectedGame>();
            List<UninstallEntry> uninstall = ReadUninstallEntries();

            Log("Entrées 'Programmes et fonctionnalités' lues : " + uninstall.Count);
            Log("");
            Log("--- Entrées qui ressemblent à des jeux / launchers ---");

            string[] interesting =
            {
                "Electronic Arts", "EA ", "Blizzard", "Battle.net", "Rockstar", "Ubisoft", "Uplay",
                "Riot", "Amazon Game", "GOG", "Xbox", "Microsoft Studios", "Activision"
            };

            foreach (UninstallEntry entry in uninstall)
            {
                string all = entry.KeyName + " " + entry.DisplayName + " " + entry.Publisher + " " + entry.UninstallString;

                if (interesting.Any(w => all.Contains(w, StringComparison.OrdinalIgnoreCase)))
                {
                    Log("• " + entry.DisplayName + "  |  éditeur : " + entry.Publisher +
                        "  |  clé : " + entry.KeyName +
                        "  |  dossier : " + (entry.InstallLocation == "" ? "(vide)" : entry.InstallLocation) +
                        "  |  désinstall : " + entry.UninstallString);
                }
            }

            Log("");

            // Chaque launcher est scanné séparément : si l'un plante, les autres continuent
            Run(found, "GOG", ScanGog);
            Run(found, "Ubisoft Connect", () => ScanUbisoft(uninstall));
            Run(found, "Riot Games", () => ScanRiot(uninstall));
            Run(found, "Amazon Games", () => ScanAmazon(uninstall));
            Run(found, "EA", () => ScanByPublisher(uninstall, "EA",
                new[] { "Electronic Arts" },
                new[] { "EA app", "EA Desktop", "Origin" }));
            Run(found, "Battle.net", () => ScanByPublisher(uninstall, "Battle.net",
                new[] { "Blizzard Entertainment" },
                new[] { "Battle.net" }));
            Run(found, "Rockstar Games", () => ScanByPublisher(uninstall, "Rockstar Games",
                new[] { "Rockstar Games" },
                new[] { "Rockstar Games Launcher", "Rockstar Games Social Club" }));
            Run(found, "Xbox", ScanXbox);

            Log("");
            Log("--- Filtrage des doublons ---");

            List<string> excluded = excludedFolders
                .Where(f => !string.IsNullOrWhiteSpace(f))
                .ToList();

            List<DetectedGame> result = new List<DetectedGame>();

            foreach (DetectedGame game in found)
            {
                // Déjà trouvé (même identifiant)
                if (result.Any(r => r.Id == game.Id))
                {
                    Log("✗ " + game.Name + " : doublon (même identifiant)");
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(game.InstallFolder))
                {
                    // Jeu acheté sur Steam (ex : jeu Ubisoft sur Steam) : il reste rangé dans Steam
                    if (game.InstallFolder.Contains(@"\steamapps\", StringComparison.OrdinalIgnoreCase))
                    {
                        Log("✗ " + game.Name + " : installé via Steam");
                        continue;
                    }

                    // Jeu déjà connu (Steam, Epic, ou déjà dans Nexus)
                    string? known = excluded.FirstOrDefault(folder => IsSameOrInside(game.InstallFolder, folder));
                    if (known != null)
                    {
                        Log("✗ " + game.Name + " : dossier déjà connu (" + known + ")");
                        continue;
                    }

                    // Même dossier qu'un jeu déjà trouvé par un autre launcher
                    if (result.Any(r => !string.IsNullOrWhiteSpace(r.InstallFolder) &&
                                        IsSameOrInside(game.InstallFolder, r.InstallFolder)))
                    {
                        Log("✗ " + game.Name + " : même dossier qu'un autre jeu trouvé");
                        continue;
                    }
                }

                Log("✓ " + game.Name + " (" + game.Platform + ") → " + game.Path + " " + game.Arguments);
                result.Add(game);
            }

            return result;
        }

        private static void Run(List<DetectedGame> found, string launcher, Func<IEnumerable<DetectedGame>> scan)
        {
            try
            {
                List<DetectedGame> games = scan().ToList();
                found.AddRange(games);

                Log("[" + launcher + "] " + games.Count + " jeu(x) trouvé(s)" +
                    (games.Count > 0 ? " : " + string.Join(", ", games.Select(g => g.Name)) : ""));
            }
            catch (Exception ex)
            {
                // Launcher absent ou illisible : on l'ignore, mais on le note
                Log("[" + launcher + "] ERREUR : " + ex.GetType().Name + " - " + ex.Message);
            }
        }

        // ---------------------------------------------------------------- GOG
        // HKLM\SOFTWARE\WOW6432Node\GOG.com\Games\<id>
        private static IEnumerable<DetectedGame> ScanGog()
        {
            List<DetectedGame> list = new List<DetectedGame>();

            using RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32);
            using RegistryKey? gamesKey = baseKey.OpenSubKey(@"SOFTWARE\GOG.com\Games");

            if (gamesKey == null)
            {
                Log("[GOG] clé de registre GOG.com\\Games introuvable");
                return list;
            }

            foreach (string id in gamesKey.GetSubKeyNames())
            {
                using RegistryKey? key = gamesKey.OpenSubKey(id);
                if (key == null)
                    continue;

                string name = Read(key, "gameName");
                string exe = Read(key, "exe");
                string folder = Read(key, "path");

                // Les DLC n'ont pas d'exécutable
                if (name == "" || !File.Exists(exe))
                    continue;

                list.Add(new DetectedGame
                {
                    Id = "gog:" + id,
                    Name = name,
                    Platform = "GOG",
                    Path = exe,
                    Arguments = Read(key, "launchParam"),
                    InstallFolder = folder
                });
            }

            return list;
        }

        // ---------------------------------------------------------------- UBISOFT CONNECT
        // HKLM\SOFTWARE\WOW6432Node\Ubisoft\Launcher\Installs\<id>
        private static IEnumerable<DetectedGame> ScanUbisoft(List<UninstallEntry> uninstall)
        {
            List<DetectedGame> list = new List<DetectedGame>();

            using RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32);
            using RegistryKey? installs = baseKey.OpenSubKey(@"SOFTWARE\Ubisoft\Launcher\Installs");

            if (installs == null)
            {
                Log("[Ubisoft Connect] clé de registre Ubisoft\\Launcher\\Installs introuvable");
                return list;
            }

            foreach (string id in installs.GetSubKeyNames())
            {
                using RegistryKey? key = installs.OpenSubKey(id);
                if (key == null)
                    continue;

                string folder = Read(key, "InstallDir");
                if (folder == "")
                    continue;

                folder = System.IO.Path.GetFullPath(folder).TrimEnd('\\', '/');
                if (!Directory.Exists(folder))
                    continue;

                // Le vrai nom est dans "Programmes et fonctionnalités" ; sinon le nom du dossier
                string name = uninstall
                    .FirstOrDefault(u => u.KeyName.Equals("Uplay Install " + id, StringComparison.OrdinalIgnoreCase))?
                    .DisplayName ?? "";

                if (name == "")
                    name = new DirectoryInfo(folder).Name;

                list.Add(new DetectedGame
                {
                    Id = "ubisoft:" + id,
                    Name = name,
                    Platform = "Ubisoft Connect",
                    Path = "uplay://launch/" + id + "/0",
                    InstallFolder = folder
                });
            }

            return list;
        }

        // ---------------------------------------------------------------- RIOT GAMES
        // Entrées "Riot Game valorant.live" : on relance avec RiotClientServices.exe
        private static IEnumerable<DetectedGame> ScanRiot(List<UninstallEntry> uninstall)
        {
            List<DetectedGame> list = new List<DetectedGame>();

            foreach (UninstallEntry entry in uninstall)
            {
                if (!entry.KeyName.StartsWith("Riot Game ", StringComparison.OrdinalIgnoreCase))
                    continue;

                Match match = Regex.Match(
                    entry.UninstallString,
                    "^\"?(?<exe>.+?RiotClientServices\\.exe)\"?\\s.*--uninstall-product=(?<product>\\S+).*--uninstall-patchline=(?<patchline>\\S+)",
                    RegexOptions.IgnoreCase);

                if (!match.Success)
                    continue;

                string exe = match.Groups["exe"].Value;
                string product = match.Groups["product"].Value.Trim('"');
                string patchline = match.Groups["patchline"].Value.Trim('"');

                // Le Riot Client lui-même n'est pas un jeu
                if (product.Contains("riot_client", StringComparison.OrdinalIgnoreCase) ||
                    !File.Exists(exe))
                    continue;

                list.Add(new DetectedGame
                {
                    Id = "riot:" + product,
                    Name = entry.DisplayName != "" ? entry.DisplayName : product,
                    Platform = "Riot Games",
                    Path = exe,
                    Arguments = "--launch-product=" + product + " --launch-patchline=" + patchline,
                    InstallFolder = entry.InstallLocation
                });
            }

            return list;
        }

        // ---------------------------------------------------------------- AMAZON GAMES
        // Désinstallation : "Amazon Game Remover.exe" -m Game -p <id>
        private static IEnumerable<DetectedGame> ScanAmazon(List<UninstallEntry> uninstall)
        {
            List<DetectedGame> list = new List<DetectedGame>();

            foreach (UninstallEntry entry in uninstall)
            {
                if (!entry.UninstallString.Contains("Amazon Game Remover", StringComparison.OrdinalIgnoreCase))
                    continue;

                Match match = Regex.Match(entry.UninstallString, "-p\\s+\"?(?<id>[^\"\\s]+)");

                if (!match.Success || entry.DisplayName == "")
                    continue;

                string id = match.Groups["id"].Value;

                list.Add(new DetectedGame
                {
                    Id = "amazon:" + id,
                    Name = entry.DisplayName,
                    Platform = "Amazon Games",
                    Path = "amazon-games://play/" + id,
                    InstallFolder = entry.InstallLocation
                });
            }

            return list;
        }

        // ---------------------------------------------------------------- EA / BATTLE.NET / ROCKSTAR
        // Ces launchers n'ont pas de liste simple : on utilise "Programmes et fonctionnalités"
        // (éditeur du jeu) puis on cherche le .exe principal dans le dossier.
        private static IEnumerable<DetectedGame> ScanByPublisher(
            List<UninstallEntry> uninstall, string platform, string[] publishers, string[] excludedNames)
        {
            List<DetectedGame> list = new List<DetectedGame>();

            foreach (UninstallEntry entry in uninstall)
            {
                if (!publishers.Any(p => entry.Publisher.Contains(p, StringComparison.OrdinalIgnoreCase)))
                    continue;

                // Les jeux Steam ont aussi une entrée ("Steam App 123") : on les ignore
                if (entry.KeyName.StartsWith("Steam App ", StringComparison.OrdinalIgnoreCase) ||
                    entry.UninstallString.Contains("steam://", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (entry.DisplayName == "" ||
                    excludedNames.Any(n => entry.DisplayName.StartsWith(n, StringComparison.OrdinalIgnoreCase)))
                    continue;

                if (entry.InstallLocation == "" || !Directory.Exists(entry.InstallLocation))
                {
                    Log("[" + platform + "] ✗ " + entry.DisplayName + " : dossier d'installation vide ou introuvable");
                    continue;
                }

                string? exe = FindMainExe(entry.InstallLocation, platform);
                if (exe == null)
                {
                    Log("[" + platform + "] ✗ " + entry.DisplayName + " : aucun .exe trouvé");
                    continue;
                }

                list.Add(new DetectedGame
                {
                    Id = platform.ToLowerInvariant() + ":" + entry.KeyName,
                    Name = entry.DisplayName,
                    Platform = platform,
                    Path = exe,
                    InstallFolder = entry.InstallLocation
                });
            }

            return list;
        }

        // ---------------------------------------------------------------- XBOX (application Xbox / Game Pass)
        // Jeux installés dans X:\XboxGames\<jeu>\Content\MicrosoftGame.config
        private static IEnumerable<DetectedGame> ScanXbox()
        {
            List<DetectedGame> list = new List<DetectedGame>();

            foreach (DriveInfo drive in DriveInfo.GetDrives())
            {
                if (drive.DriveType != DriveType.Fixed || !drive.IsReady)
                    continue;

                string root = System.IO.Path.Combine(drive.RootDirectory.FullName, "XboxGames");
                if (!Directory.Exists(root))
                    continue;

                Log("[Xbox] dossier trouvé : " + root);

                foreach (string gameFolder in Directory.GetDirectories(root))
                {
                    try
                    {
                        string content = System.IO.Path.Combine(gameFolder, "Content");
                        string config = System.IO.Path.Combine(content, "MicrosoftGame.config");

                        if (!File.Exists(config))
                            continue;

                        XDocument doc = XDocument.Load(config);

                        XElement? identity = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Identity");
                        string packageName = identity?.Attribute("Name")?.Value ?? "";
                        string publisher = identity?.Attribute("Publisher")?.Value ?? "";

                        if (packageName == "" || publisher == "")
                            continue;

                        // Les extensions (DLC) n'ont pas d'exécutable : ce ne sont pas des jeux à part
                        XElement? executable = doc.Descendants()
                            .FirstOrDefault(e => e.Name.LocalName == "Executable");

                        if (executable == null)
                        {
                            Log("[Xbox] ✗ " + new DirectoryInfo(gameFolder).Name + " : extension / DLC ignorée");
                            continue;
                        }

                        string appId = executable.Attribute("Id")?.Value ?? "Game";

                        string name = doc.Descendants()
                            .FirstOrDefault(e => e.Name.LocalName == "ShellVisuals")?
                            .Attribute("DefaultDisplayName")?.Value ?? "";

                        // Nom traduit dans un autre fichier : on prend le nom du dossier
                        if (name == "" || name.StartsWith("ms-resource", StringComparison.OrdinalIgnoreCase))
                            name = new DirectoryInfo(gameFolder).Name;

                        string packageFamilyName = packageName + "_" + GetPublisherId(publisher);

                        list.Add(new DetectedGame
                        {
                            Id = "xbox:" + packageName,
                            Name = name,
                            Platform = "Xbox",
                            // Lien de lancement des applis Windows / Xbox
                            Path = @"shell:AppsFolder\" + packageFamilyName + "!" + appId,
                            InstallFolder = content
                        });
                    }
                    catch
                    {
                    }
                }
            }

            return list;
        }

        // Calcule l'identifiant d'éditeur Windows (les 13 caractères après "_" dans un nom d'appli)
        private static string GetPublisherId(string publisher)
        {
            const string alphabet = "0123456789abcdefghjkmnpqrstvwxyz";

            byte[] hash = SHA256.HashData(Encoding.Unicode.GetBytes(publisher));

            StringBuilder bits = new StringBuilder();
            for (int i = 0; i < 8; i++)
                bits.Append(Convert.ToString(hash[i], 2).PadLeft(8, '0'));
            bits.Append('0');

            StringBuilder id = new StringBuilder();
            for (int i = 0; i < 13; i++)
                id.Append(alphabet[Convert.ToInt32(bits.ToString(i * 5, 5), 2)]);

            return id.ToString();
        }

        // ---------------------------------------------------------------- OUTILS

        // Trouve le .exe principal d'un jeu
        private static string? FindMainExe(string folder, string platform)
        {
            List<FileInfo> exes = new List<FileInfo>();

            try
            {
                EnumerationOptions options = new EnumerationOptions
                {
                    RecurseSubdirectories = true,
                    MaxRecursionDepth = 2,
                    IgnoreInaccessible = true
                };

                foreach (string file in Directory.EnumerateFiles(folder, "*.exe", options))
                {
                    string name = System.IO.Path.GetFileNameWithoutExtension(file);

                    if (!IsHelperExe(name))
                        exes.Add(new FileInfo(file));
                }
            }
            catch
            {
            }

            if (exes.Count == 0)
                return null;

            string rootFolder = System.IO.Path.GetFullPath(folder).TrimEnd('\\');

            bool InRoot(FileInfo f) =>
                string.Equals(f.DirectoryName?.TrimEnd('\\'), rootFolder, StringComparison.OrdinalIgnoreCase);

            // Battle.net : "<Jeu> Launcher.exe" lance le jeu via Battle.net
            if (platform == "Battle.net")
            {
                FileInfo? launcher = exes.FirstOrDefault(f =>
                    InRoot(f) && f.Name.EndsWith(" Launcher.exe", StringComparison.OrdinalIgnoreCase));

                if (launcher != null)
                    return launcher.FullName;
            }

            // Rockstar : PlayGTAV.exe, PlayRDR2.exe...
            if (platform == "Rockstar Games")
            {
                FileInfo? play = exes.FirstOrDefault(f =>
                    InRoot(f) && f.Name.StartsWith("Play", StringComparison.OrdinalIgnoreCase));

                if (play != null)
                    return play.FullName;
            }

            // Sinon : le plus gros .exe est presque toujours le jeu
            return exes.OrderByDescending(f => f.Length).First().FullName;
        }

        private static readonly string[] helperWords =
        {
            "unins", "setup", "install", "crash", "report", "redist", "vcredist", "dxsetup",
            "cleanup", "touchup", "anticheat", "battleye", "be_service", "updater", "prereq",
            "dotnet", "directx", "activation", "overlay", "cefprocess", "webhelper", "quicksfv"
        };

        private static bool IsHelperExe(string name)
        {
            return helperWords.Any(w => name.Contains(w, StringComparison.OrdinalIgnoreCase));
        }

        private static List<UninstallEntry> ReadUninstallEntries()
        {
            List<UninstallEntry> entries = new List<UninstallEntry>();

            (RegistryHive hive, RegistryView view)[] places =
            {
                (RegistryHive.LocalMachine, RegistryView.Registry64),
                (RegistryHive.LocalMachine, RegistryView.Registry32),
                (RegistryHive.CurrentUser, RegistryView.Registry64)
            };

            foreach (var (hive, view) in places)
            {
                try
                {
                    using RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view);
                    using RegistryKey? uninstallKey =
                        baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");

                    if (uninstallKey == null)
                        continue;

                    foreach (string keyName in uninstallKey.GetSubKeyNames())
                    {
                        try
                        {
                            using RegistryKey? key = uninstallKey.OpenSubKey(keyName);
                            if (key == null)
                                continue;

                            string location = Read(key, "InstallLocation").Trim('"');
                            if (location != "")
                                location = System.IO.Path.GetFullPath(location).TrimEnd('\\', '/');

                            entries.Add(new UninstallEntry
                            {
                                KeyName = keyName,
                                DisplayName = Read(key, "DisplayName"),
                                Publisher = Read(key, "Publisher"),
                                InstallLocation = location,
                                UninstallString = Read(key, "UninstallString")
                            });
                        }
                        catch
                        {
                        }
                    }
                }
                catch
                {
                }
            }

            return entries;
        }

        private static string Read(RegistryKey key, string name)
        {
            return (key.GetValue(name) as string ?? "").Trim();
        }

        private static bool IsSameOrInside(string folder, string parent)
        {
            try
            {
                string f = System.IO.Path.GetFullPath(folder).TrimEnd('\\', '/') + "\\";
                string p = System.IO.Path.GetFullPath(parent).TrimEnd('\\', '/') + "\\";

                return f.StartsWith(p, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }
    }
}
