using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Nexus
{
    // Surveille un jeu lancé depuis Nexus et compte le temps de jeu
    public static class PlayTimeTracker
    {
        // Jeux en cours de suivi (pour ne pas compter deux fois le même jeu)
        private static readonly HashSet<Game> trackedGames = new HashSet<Game>();

        private const int CheckIntervalSeconds = 5;     // vérification toutes les 5 s
        private const int StartTimeoutSeconds = 180;    // le jeu a 3 min pour démarrer
        private const int SaveIntervalSeconds = 60;     // sauvegarde toutes les minutes

        /// <param name="onProgress">appelé régulièrement pour sauvegarder / rafraîchir l'affichage</param>
        public static async Task TrackAsync(Game game, Action onProgress)
        {
            if (string.IsNullOrWhiteSpace(game.InstallFolder) ||
                !Directory.Exists(game.InstallFolder))
                return;

            if (!trackedGames.Add(game))
                return; // déjà suivi

            try
            {
                // Noms des .exe du dossier du jeu (ex : "eldenring", "start_protected_game")
                HashSet<string> exeNames = await Task.Run(() => GetExeNames(game.InstallFolder));

                if (exeNames.Count == 0)
                    return;

                // 1) Attendre que le jeu démarre (les launchers peuvent prendre du temps)
                int waited = 0;

                while (!await Task.Run(() => IsRunning(game.InstallFolder, exeNames)))
                {
                    if (waited >= StartTimeoutSeconds)
                        return; // le jeu n'a jamais démarré

                    await Task.Delay(CheckIntervalSeconds * 1000);
                    waited += CheckIntervalSeconds;
                }

                // 2) Compter tant que le jeu tourne
                DateTime lastTick = DateTime.Now;
                int sinceLastSave = 0;

                while (await Task.Run(() => IsRunning(game.InstallFolder, exeNames)))
                {
                    await Task.Delay(CheckIntervalSeconds * 1000);

                    DateTime now = DateTime.Now;
                    int elapsed = (int)(now - lastTick).TotalSeconds;
                    lastTick = now;

                    // Si le PC s'est mis en veille, on ne compte pas ce temps-là
                    if (elapsed > CheckIntervalSeconds * 6)
                        elapsed = CheckIntervalSeconds;

                    game.PlayTimeSeconds += elapsed;
                    game.LastPlayed = now;

                    sinceLastSave += elapsed;
                    if (sinceLastSave >= SaveIntervalSeconds)
                    {
                        sinceLastSave = 0;
                        onProgress();
                    }
                }

                onProgress();
            }
            catch
            {
                // Le suivi ne doit jamais faire planter Nexus
            }
            finally
            {
                trackedGames.Remove(game);
            }
        }

        private static HashSet<string> GetExeNames(string folder)
        {
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                EnumerationOptions options = new EnumerationOptions
                {
                    RecurseSubdirectories = true,
                    MaxRecursionDepth = 4,
                    IgnoreInaccessible = true
                };

                foreach (string exe in Directory.EnumerateFiles(folder, "*.exe", options))
                    names.Add(Path.GetFileNameWithoutExtension(exe));
            }
            catch
            {
            }

            return names;
        }

        // Un des .exe du jeu est-il en cours d'exécution ?
        private static bool IsRunning(string folder, HashSet<string> exeNames)
        {
            string fullFolder = Path.GetFullPath(folder).TrimEnd('\\') + "\\";

            foreach (Process process in Process.GetProcesses())
            {
                try
                {
                    if (!exeNames.Contains(process.ProcessName))
                        continue;

                    // On vérifie que le programme vient bien du dossier du jeu
                    // (certains jeux protégés refusent cette vérification : on les accepte quand même)
                    try
                    {
                        string? path = process.MainModule?.FileName;

                        if (path != null &&
                            !path.StartsWith(fullFolder, StringComparison.OrdinalIgnoreCase))
                            continue;
                    }
                    catch
                    {
                    }

                    return true;
                }
                finally
                {
                    process.Dispose();
                }
            }

            return false;
        }
    }
}
