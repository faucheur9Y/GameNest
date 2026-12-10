
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Nexus
{
    public class Game
    {
        public string Name { get; set; } = "";
        public string Path { get; set; } = "";
        public string Platform { get; set; } = "Autre";
        public string Status { get; set; } = "";
        public bool IsInstalled { get; set; }
        public bool Favorite { get; set; }
        public string CoverPath { get; set; } = "";
        public string InstallUrl { get; set; } = "";
        public string SteamAppId { get; set; } = "";
        public string EpicAppName { get; set; } = "";
        public string InstallFolder { get; set; } = "";
        public string Arguments { get; set; } = "";     // arguments de lancement (Riot, GOG...)
        public string ExternalId { get; set; } = "";
        public DateTime? AddedDate { get; set; }        // date d'ajout dans Nexus

        // Identifiant d'import (vide pour un jeu ajouté à la main)
        public string ImportKey =>
            SteamAppId != "" ? "steam:" + SteamAppId :
            EpicAppName != "" ? "epic:" + EpicAppName :
            ExternalId;    // identifiant chez le launcher, ex : "gog:1207658924"

        // TEMPS DE JEU
        public long PlayTimeSeconds { get; set; }
        public DateTime? LastPlayed { get; set; }

        public string FavoriteLabel => Favorite ? "★ Favori" : "☆ Favori";
        public string FavoriteIcon => Favorite ? "★" : "☆";

        // Affiché à la place de la jaquette si elle n'existe pas (ex : "GT" pour Gran Turismo)
        public string Initials
        {
            get
            {
                string[] words = Name.Split(new[] { ' ', '-', ':', '_' }, StringSplitOptions.RemoveEmptyEntries);
                string letters = string.Concat(words.Take(2).Select(w => char.ToUpper(w[0])));
                return letters == "" ? "?" : letters;
            }
        }
        public string LaunchLabel => IsInstalled ? "JOUER" : "INSTALLER";

        // Ex : "⏱ 12 h 30  •  hier"
        public string PlayInfoLabel
        {
            get
            {
                if (LastPlayed == null && PlayTimeSeconds == 0)
                    return "⏱ Jamais joué";

                string time;
                long minutes = PlayTimeSeconds / 60;

                if (minutes < 1)
                    time = "moins d'1 min";
                else if (minutes < 60)
                    time = minutes + " min";
                else
                    time = (minutes / 60) + " h " + (minutes % 60).ToString("00");

                return "⏱ " + time + "  •  " + LastPlayedText();
            }
        }

        private string LastPlayedText()
        {
            if (LastPlayed == null)
                return "jamais lancé";

            int days = (DateTime.Today - LastPlayed.Value.Date).Days;

            return days switch
            {
                0 => "aujourd'hui",
                1 => "hier",
                < 7 => "il y a " + days + " jours",
                _ => "le " + LastPlayed.Value.ToString("dd/MM/yyyy")
            };
        }
    }

    public partial class MainWindow : Window
    {
        private List<Game> games = new List<Game>();
        private string filterMode = "all";
        private string sortMode = "name";
        private bool sortReady = false;

        private readonly string savePath =
            System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Nexus",
                "games.json");

        public MainWindow()
        {
            InitializeComponent();
            NexusSettings settings = NexusSettings.Load();
            ApplyTheme(settings.Theme);
            SelectSortMode(settings.SortMode);

            // Numéro de version (donné automatiquement à la compilation)
            Version? version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            if (version != null)
                VersionText.Text = "GAMENEST  •  VERSION " + version.Major + "." + version.Minor + "." + version.Build;
            LoadGames();
            RefreshGames();

            Loaded += async (s, e) =>
            {
                await ConfigureApiKeyAsync();

                // Cherche les jeux installés depuis la dernière ouverture
                if (NexusSettings.Load().AutoImportOnStartup)
                    await ImportGamesAsync(silent: true);

                await LoadMissingCoversAsync();
            };
        }
        private void Settings_Click(object sender, RoutedEventArgs e)
        {
            SettingsWindow settingsWindow = new SettingsWindow();
            settingsWindow.Owner = this;
            settingsWindow.ShowDialog();
        }

        // RECHERCHE AUTOMATIQUE DES JAQUETTES MANQUANTES
        private async Task LoadMissingCoversAsync()
        {
            NexusSettings settings = NexusSettings.Load();

            // L'utilisateur a désactivé les téléchargements en ligne
            if (!settings.DownloadCoversOnline)
                return;

            SteamGridDBService? service = null;

            if (!string.IsNullOrWhiteSpace(settings.SteamGridDBApiKey))
                service = new SteamGridDBService(settings.SteamGridDBApiKey);

            foreach (Game game in games.ToList())
            {
                if (!string.IsNullOrWhiteSpace(game.CoverPath) &&
                    File.Exists(game.CoverPath))
                    continue;

                string? cover = await FindCoverAsync(game, service);

                if (!string.IsNullOrWhiteSpace(cover))
                {
                    game.CoverPath = cover;
                    SaveGames();
                    RefreshGames();
                }
            }
        }

        // CHERCHE UNE JAQUETTE : image officielle Steam, sinon SteamGridDB
        internal static async Task<string?> FindCoverAsync(Game game, SteamGridDBService? service)
        {
            string? cover = null;

            if (!string.IsNullOrWhiteSpace(game.SteamAppId))
                cover = await SteamLibraryScanner.DownloadSteamCoverAsync(game.SteamAppId);

            if (cover == null && service != null)
                cover = await service.DownloadCoverAsync(game.Name);

            return cover;
        }

        // IMPORTER LES JEUX INSTALLES (TOUS LES LAUNCHERS)
        private async void ImportGames_Click(object sender, RoutedEventArgs e)
        {
            await ImportGamesAsync(silent: false);
        }

        private bool importRunning = false;

        /// <param name="silent">true au démarrage : pas de fenêtres de message, juste un petit texte</param>
        private async Task ImportGamesAsync(bool silent)
        {
            if (importRunning)
                return;

            importRunning = true;
            ImportButton.IsEnabled = false;
            ImportButton.Content = "Recherche...";

            try
            {
                // Les scans se font en arrière-plan pour ne pas figer la fenêtre
                List<SteamGameInfo> steamGames =
                    await Task.Run(() => SteamLibraryScanner.GetInstalledGames());

                List<EpicGameInfo> epicGames =
                    await Task.Run(() => EpicLibraryScanner.GetInstalledGames());

                // Autres launchers (GOG, Ubisoft, EA, Battle.net, Riot, Rockstar, Amazon, Xbox)
                // On leur donne les dossiers déjà connus pour éviter les doublons
                List<string> knownFolders = steamGames.Select(g => g.InstallFolder)
                    .Concat(epicGames.Select(g => g.InstallFolder))
                    .Concat(games.Select(g => g.InstallFolder))
                    .ToList();

                List<DetectedGame> otherGames =
                    await Task.Run(() => LauncherScanner.ScanAll(knownFolders));

                LauncherScanner.Log("");
                LauncherScanner.Log("--- Ajout dans GameNest ---");

                // Jeux que l'utilisateur a supprimés : on ne les remet pas
                HashSet<string> ignored = new HashSet<string>(NexusSettings.Load().IgnoredGameIds);

                List<Game> added = new List<Game>();
                int steamAdded = 0;
                int epicAdded = 0;
                Dictionary<string, int> otherAdded = new Dictionary<string, int>();

                // STEAM
                foreach (SteamGameInfo steamGame in steamGames)
                {
                    if (ignored.Contains("steam:" + steamGame.AppId))
                        continue;

                    if (games.Any(g =>
                            g.SteamAppId == steamGame.AppId ||
                            string.Equals(g.Name, steamGame.Name, StringComparison.OrdinalIgnoreCase)))
                        continue;

                    Game game = new Game
                    {
                        Name = steamGame.Name,
                        Path = "steam://rungameid/" + steamGame.AppId,
                        Platform = "Steam",
                        Status = "Installé",
                        IsInstalled = true,
                        SteamAppId = steamGame.AppId,
                        InstallFolder = steamGame.InstallFolder,
                        AddedDate = DateTime.Now
                    };

                    games.Add(game);
                    added.Add(game);
                    steamAdded++;
                }

                // EPIC GAMES
                foreach (EpicGameInfo epicGame in epicGames)
                {
                    if (ignored.Contains("epic:" + epicGame.AppName))
                        continue;

                    if (games.Any(g =>
                            g.EpicAppName == epicGame.AppName ||
                            string.Equals(g.Name, epicGame.Name, StringComparison.OrdinalIgnoreCase)))
                        continue;

                    Game game = new Game
                    {
                        Name = epicGame.Name,
                        Path = epicGame.LaunchUrl,
                        Platform = "Epic Games",
                        Status = "Installé",
                        IsInstalled = true,
                        EpicAppName = epicGame.AppName,
                        InstallFolder = epicGame.InstallFolder,
                        AddedDate = DateTime.Now
                    };

                    games.Add(game);
                    added.Add(game);
                    epicAdded++;
                }

                // AUTRES LAUNCHERS
                foreach (DetectedGame detected in otherGames)
                {
                    if (ignored.Contains(detected.Id))
                    {
                        LauncherScanner.Log("✗ " + detected.Name + " : supprimé par l'utilisateur");
                        continue;
                    }

                    if (games.Any(g =>
                            g.ExternalId == detected.Id ||
                            string.Equals(g.Name, detected.Name, StringComparison.OrdinalIgnoreCase)))
                    {
                        LauncherScanner.Log("✗ " + detected.Name + " : déjà dans GameNest");
                        continue;
                    }

                    LauncherScanner.Log("✓ ajouté : " + detected.Name + " (" + detected.Platform + ")");

                    Game game = new Game
                    {
                        Name = detected.Name,
                        Path = detected.Path,
                        Arguments = detected.Arguments,
                        Platform = detected.Platform,
                        Status = "Installé",
                        IsInstalled = true,
                        ExternalId = detected.Id,
                        InstallFolder = detected.InstallFolder,
                        AddedDate = DateTime.Now
                    };

                    games.Add(game);
                    added.Add(game);

                    otherAdded[detected.Platform] = otherAdded.GetValueOrDefault(detected.Platform) + 1;
                }

                LauncherScanner.SaveLog();

                if (added.Count == 0)
                {
                    if (silent)
                        return;

                    MessageBox.Show(
                        steamGames.Count + epicGames.Count + otherGames.Count == 0
                            ? "Aucun jeu installé n'a été trouvé."
                            : "Tous tes jeux sont déjà dans GameNest.",
                        "GameNest", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                SaveGames();
                RefreshGames();

                // Résumé : seulement les plateformes où des jeux ont été ajoutés
                StringBuilder summary = new StringBuilder(added.Count + " jeu(x) ajouté(s) :\n");

                if (steamAdded > 0)
                    summary.Append("\n• Steam : " + steamAdded);
                if (epicAdded > 0)
                    summary.Append("\n• Epic Games : " + epicAdded);
                foreach (var platform in otherAdded)
                    summary.Append("\n• " + platform.Key + " : " + platform.Value);

                if (silent)
                    ShowStatus("✓ " + added.Count + (added.Count > 1 ? " nouveaux jeux ajoutés" : " nouveau jeu ajouté"));
                else
                    MessageBox.Show(summary.ToString(),
                        "GameNest", MessageBoxButton.OK, MessageBoxImage.Information);

                // Jaquettes des nouveaux jeux
                ImportButton.Content = "Jaquettes...";

                NexusSettings settings = NexusSettings.Load();
                SteamGridDBService? service = string.IsNullOrWhiteSpace(settings.SteamGridDBApiKey)
                    ? null
                    : new SteamGridDBService(settings.SteamGridDBApiKey);

                // (aucun téléchargement si l'utilisateur l'a désactivé dans les Paramètres)
                foreach (Game game in settings.DownloadCoversOnline ? added : new List<Game>())
                {
                    string? cover = await FindCoverAsync(game, service);

                    if (!string.IsNullOrWhiteSpace(cover))
                    {
                        game.CoverPath = cover;
                        SaveGames();
                        RefreshGames();
                    }
                }

                if (!silent && settings.DownloadCoversOnline && epicAdded + otherAdded.Values.Sum() > 0 && service == null)
                {
                    MessageBox.Show(
                        "Pour avoir les jaquettes des jeux qui ne viennent pas de Steam, ajoute ta clé SteamGridDB dans les Paramètres.",
                        "GameNest", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                if (!silent)
                    MessageBox.Show("Erreur pendant l'import : " + ex.Message, "GameNest",
                        MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                importRunning = false;
                ImportButton.IsEnabled = true;
                ImportButton.Content = "⟳   Importer mes jeux";
            }
        }

        // PETIT MESSAGE A COTE DU NOMBRE DE JEUX (disparaît tout seul)
        private int statusVersion = 0;

        private async void ShowStatus(string message)
        {
            int version = ++statusVersion;

            StatusText.Text = message;
            StatusText.Visibility = Visibility.Visible;

            await Task.Delay(8000);

            // Un autre message a pu arriver entre-temps
            if (version == statusVersion)
                StatusText.Visibility = Visibility.Collapsed;
        }

        // FENETRE DE CLE API (au premier lancement)
        private Task ConfigureApiKeyAsync()
        {
            NexusSettings settings = NexusSettings.Load();

            // Déjà configurée, ou l'utilisateur a choisi "Plus tard"
            if (!string.IsNullOrWhiteSpace(settings.SteamGridDBApiKey) || settings.ApiKeyPromptDismissed)
                return Task.CompletedTask;

            Window dialog = new Window
            {
                Title = "Jaquettes automatiques - GameNest",
                Width = 500,
                SizeToContent = SizeToContent.Height,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                ResizeMode = ResizeMode.NoResize,
                Background = new SolidColorBrush(Color.FromRgb(17, 19, 26)),
                Foreground = Brushes.White
            };

            StackPanel panel = new StackPanel { Margin = new Thickness(28) };

            TextBlock title = new TextBlock
            {
                Text = "JAQUETTES AUTOMATIQUES",
                FontSize = 22,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 12)
            };
            title.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");

            TextBlock text = new TextBlock
            {
                Text = "GameNest récupère tout seul les jaquettes des jeux Steam. " +
                       "Pour les autres plateformes, il utilise SteamGridDB : crée un compte gratuit, " +
                       "puis colle ta clé API ici.",
                TextWrapping = TextWrapping.Wrap,
                Foreground = new SolidColorBrush(Color.FromRgb(208, 208, 222)),
                LineHeight = 20,
                Margin = new Thickness(0, 0, 0, 10)
            };

            // Lien cliquable vers la page de la clé
            Hyperlink link = new Hyperlink(new Run("Obtenir ma clé sur steamgriddb.com  →"))
            {
                NavigateUri = new Uri("https://www.steamgriddb.com/profile/preferences/api"),
                TextDecorations = null
            };
            link.SetResourceReference(TextElement.ForegroundProperty, "AccentBrush");
            link.RequestNavigate += (s, e) =>
            {
                try
                {
                    Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
                }
                catch
                {
                }
            };

            TextBlock linkText = new TextBlock
            {
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 18)
            };
            linkText.Inlines.Add(link);

            TextBox keyBox = new TextBox
            {
                Height = 40,
                FontSize = 14,
                Margin = new Thickness(0, 0, 0, 20)
            };

            StackPanel buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            Button laterButton = new Button
            {
                Content = "Plus tard",
                Height = 40,
                Padding = new Thickness(18, 0, 18, 0),
                Margin = new Thickness(0, 0, 10, 0)
            };

            laterButton.Click += (s, e) =>
            {
                // On ne redemande plus au démarrage (la clé reste modifiable dans les Paramètres)
                settings.ApiKeyPromptDismissed = true;
                settings.Save();
                dialog.Close();
            };

            Button saveButton = new Button
            {
                Content = "ENREGISTRER",
                Height = 40,
                Padding = new Thickness(20, 0, 20, 0),
                FontWeight = FontWeights.Bold,
                IsDefault = true
            };
            saveButton.SetResourceReference(Button.BackgroundProperty, "AccentBrush");

            saveButton.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(keyBox.Text))
                {
                    MessageBox.Show("Colle ta clé API, ou clique sur « Plus tard ».", "GameNest");
                    return;
                }

                settings.SteamGridDBApiKey = keyBox.Text.Trim();
                settings.Save();
                dialog.DialogResult = true;
            };

            buttons.Children.Add(laterButton);
            buttons.Children.Add(saveButton);

            panel.Children.Add(title);
            panel.Children.Add(text);
            panel.Children.Add(linkText);
            panel.Children.Add(keyBox);
            panel.Children.Add(buttons);

            dialog.Content = panel;
            dialog.Loaded += (s, e) => keyBox.Focus();
            dialog.ShowDialog();

            return Task.CompletedTask;
        }

        // AJOUTER UN JEU INSTALLE
        private async void AddGame_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "Fichiers exécutables (*.exe)|*.exe";
            dialog.Title = "Sélectionner le jeu";

            if (dialog.ShowDialog() == true)
            {
                string name = System.IO.Path.GetFileNameWithoutExtension(dialog.FileName);

                Game game = new Game
                {
                    Name = name,
                    Path = dialog.FileName,
                    AddedDate = DateTime.Now,
                    InstallFolder = System.IO.Path.GetDirectoryName(dialog.FileName) ?? "",
                    Platform = "Autre",
                    Status = "Installé",
                    IsInstalled = true
                };

                games.Add(game);
                SaveGames();
                RefreshGames();

                await DownloadCoverForGameAsync(game);
            }
        }

        // AJOUTER UN JEU NON INSTALLE
        private void AddUninstalledGame_Click(object sender, RoutedEventArgs e)
        {
            SolidColorBrush darkBackground = new SolidColorBrush(Color.FromRgb(30, 32, 42));
            SolidColorBrush labelColor = new SolidColorBrush(Color.FromRgb(208, 208, 222));

            Window dialog = new Window
            {
                Title = "Ajouter un jeu",
                Width = 420,
                SizeToContent = SizeToContent.Height,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                Background = darkBackground,
                ResizeMode = ResizeMode.NoResize
            };

            StackPanel form = new StackPanel { Margin = new Thickness(20) };

            // Petite fonction pour créer une étiquette au-dessus de chaque champ
            TextBlock MakeLabel(string text) => new TextBlock
            {
                Text = text,
                Foreground = labelColor,
                Margin = new Thickness(0, 0, 0, 6)
            };

            form.Children.Add(new TextBlock
            {
                Text = "Ajouter un jeu non installé",
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 0, 18)
            });

            // NOM
            form.Children.Add(MakeLabel("Nom du jeu"));

            TextBox nameBox = new TextBox
            {
                Height = 35,
                Margin = new Thickness(0, 0, 0, 14),
                Padding = new Thickness(6),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            form.Children.Add(nameBox);

            // PLATEFORME
            form.Children.Add(MakeLabel("Plateforme"));

            ComboBox platformBox = new ComboBox
            {
                Height = 35,
                Margin = new Thickness(0, 0, 0, 14),
                VerticalContentAlignment = VerticalAlignment.Center
            };

            foreach (string platform in Platforms.All)
                platformBox.Items.Add(platform);

            platformBox.SelectedIndex = 0;
            form.Children.Add(platformBox);

            // LIEN
            form.Children.Add(MakeLabel("Lien d'installation (optionnel)"));

            TextBox urlBox = new TextBox
            {
                Height = 35,
                Margin = new Thickness(0, 0, 0, 20),
                Padding = new Thickness(6),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            form.Children.Add(urlBox);

            // BOUTONS
            StackPanel panel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            Button cancelButton = new Button
            {
                Content = "Annuler",
                Width = 90,
                Height = 35,
                Margin = new Thickness(0, 0, 10, 0)
            };

            cancelButton.Click += (s, args) => dialog.Close();

            Button saveButton = new Button
            {
                Content = "Ajouter",
                Width = 90,
                Height = 35,
                IsDefault = true
            };

            saveButton.Click += async (s, args) =>
            {
                if (string.IsNullOrWhiteSpace(nameBox.Text))
                {
                    MessageBox.Show("Entre le nom du jeu.");
                    return;
                }

                Game game = new Game
                {
                    Name = nameBox.Text.Trim(),
                    Platform = platformBox.SelectedItem?.ToString() ?? "Autre",
                    Status = "Non installé",
                    IsInstalled = false,
                    InstallUrl = urlBox.Text.Trim(),
                    AddedDate = DateTime.Now
                };

                games.Add(game);
                SaveGames();
                RefreshGames();

                // On ferme tout de suite, la jaquette se télécharge en arrière-plan
                dialog.Close();

                await DownloadCoverForGameAsync(game);
            };

            panel.Children.Add(cancelButton);
            panel.Children.Add(saveButton);
            form.Children.Add(panel);

            dialog.Content = form;
            dialog.Loaded += (s, args) => nameBox.Focus();
            dialog.ShowDialog();
        }

        // TELECHARGEMENT DE LA JAQUETTE
        private async Task DownloadCoverForGameAsync(Game game)
        {
            NexusSettings settings = NexusSettings.Load();

            // Pas de clé, ou téléchargements désactivés : la carte affiche les initiales du jeu
            if (!settings.DownloadCoversOnline || string.IsNullOrWhiteSpace(settings.SteamGridDBApiKey))
                return;

            try
            {
                SteamGridDBService service =
                    new SteamGridDBService(settings.SteamGridDBApiKey);

                string? cover = await service.DownloadCoverAsync(game.Name);

                if (!string.IsNullOrWhiteSpace(cover))
                {
                    game.CoverPath = cover;
                    SaveGames();
                    RefreshGames();
                }
            }
            catch
            {
                MessageBox.Show("Impossible de récupérer la jaquette de " + game.Name);
            }
        }

        // LANCER OU INSTALLER
        private async void PlayGame_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is Game game)
                await LaunchGameAsync(game);
        }

        // LANCER UN JEU (ou ouvrir son lien d'installation)
        private async Task LaunchGameAsync(Game game)
        {
            {
                if (game.IsInstalled)
                {
                    try
                    {
                        // Les jeux Steam / Epic se lancent par un lien, pas par un .exe
                        bool isShellLink = game.Path.StartsWith("shell:", StringComparison.OrdinalIgnoreCase);
                        bool isLauncherLink = game.Path.Contains("://") || isShellLink;

                        if (!isLauncherLink && !File.Exists(game.Path))
                        {
                            MessageBox.Show("Le fichier du jeu est introuvable.");
                            return;
                        }

                        ProcessStartInfo startInfo = new ProcessStartInfo
                        {
                            FileName = game.Path,
                            Arguments = game.Arguments,
                            UseShellExecute = true
                        };

                        // Jeux Xbox : lancés par l'explorateur Windows
                        if (isShellLink)
                        {
                            startInfo.FileName = "explorer.exe";
                            startInfo.Arguments = game.Path;
                        }

                        // Beaucoup de jeux ont besoin d'être lancés depuis leur propre dossier
                        if (!isLauncherLink)
                            startInfo.WorkingDirectory = System.IO.Path.GetDirectoryName(game.Path) ?? "";

                        Process.Start(startInfo);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Impossible de lancer le jeu : " + ex.Message);
                        return;
                    }

                    game.LastPlayed = DateTime.Now;
                    SaveGames();
                    RefreshGames();

                    // Suivi du temps de jeu
                    if (string.IsNullOrWhiteSpace(game.InstallFolder))
                    {
                        game.InstallFolder = await Task.Run(() => FindInstallFolder(game));
                        SaveGames();
                    }

                    await PlayTimeTracker.TrackAsync(game, () =>
                    {
                        SaveGames();
                        RefreshGames();
                    });
                }
                else
                {
                    if (!string.IsNullOrWhiteSpace(game.InstallUrl))
                    {
                        try
                        {
                            Process.Start(new ProcessStartInfo
                            {
                                FileName = game.InstallUrl,
                                UseShellExecute = true
                            });
                        }
                        catch
                        {
                            MessageBox.Show("Impossible d'ouvrir le lien.");
                        }
                    }
                    else
                    {
                        MessageBox.Show(
                            "Aucun lien d'installation n'a été renseigné pour ce jeu.");
                    }
                }
            }
        }

        // RETROUVE LE DOSSIER D'UN JEU (pour les jeux ajoutés avant le suivi du temps)
        private static string FindInstallFolder(Game game)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(game.SteamAppId))
                {
                    return SteamLibraryScanner.GetInstalledGames()
                        .FirstOrDefault(g => g.AppId == game.SteamAppId)?.InstallFolder ?? "";
                }

                if (!string.IsNullOrWhiteSpace(game.EpicAppName))
                {
                    return EpicLibraryScanner.GetInstalledGames()
                        .FirstOrDefault(g => g.AppName == game.EpicAppName)?.InstallFolder ?? "";
                }

                if (File.Exists(game.Path))
                    return System.IO.Path.GetDirectoryName(game.Path) ?? "";
            }
            catch
            {
            }

            return "";
        }

        // FAVORIS
        private void FavoriteGame_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is Game game)
            {
                game.Favorite = !game.Favorite;
                SaveGames();
                RefreshGames();
            }
        }

        // MODIFIER UN JEU
        private void EditGame_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is Game game)
                EditGame(game);
        }

        private void EditGame(Game game)
        {
            EditGameWindow editWindow = new EditGameWindow(game)
            {
                Owner = this
            };

            if (editWindow.ShowDialog() == true)
            {
                SaveGames();
                RefreshGames();
            }
        }

        // FICHE DETAILLEE (clic sur la jaquette)
        private async void Cover_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is Game game)
                await OpenDetailsAsync(game);
        }

        private async Task OpenDetailsAsync(Game game)
        {
            GameDetailsWindow details = new GameDetailsWindow(game)
            {
                Owner = this
            };

            details.ShowDialog();

            if (details.Changed)
            {
                SaveGames();
                RefreshGames();
            }

            if (details.RequestedAction == "play")
                await LaunchGameAsync(game);
            else if (details.RequestedAction == "edit")
                EditGame(game);
        }

        // SUPPRIMER
        private void RemoveGame_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is Game game)
            {
                bool imported = game.ImportKey != "";

                MessageBoxResult result = MessageBox.Show(
                    "Supprimer " + game.Name + " de GameNest ?" +
                    (imported ? "\n\nLe jeu ne sera plus importé automatiquement " +
                                "(tu peux annuler ça dans les Paramètres)." : ""),
                    "Confirmation",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    // On retient le jeu pour ne pas le réimporter
                    if (imported)
                    {
                        NexusSettings settings = NexusSettings.Load();

                        if (!settings.IgnoredGameIds.Contains(game.ImportKey))
                        {
                            settings.IgnoredGameIds.Add(game.ImportKey);
                            settings.Save();
                        }
                    }

                    games.Remove(game);
                    SaveGames();
                    RefreshGames();
                }
            }
        }

        // FILTRE TOUS
        private void ShowAll_Click(object sender, RoutedEventArgs e)
        {
            filterMode = "all";
            RefreshGames();
        }

        // FILTRE FAVORIS
        private void ShowFavorites_Click(object sender, RoutedEventArgs e)
        {
            filterMode = "favorites";
            RefreshGames();
        }

        // FILTRE INSTALLES
        private void ShowInstalled_Click(object sender, RoutedEventArgs e)
        {
            filterMode = "installed";
            RefreshGames();
        }

        // FILTRE NON INSTALLES
        private void ShowUninstalled_Click(object sender, RoutedEventArgs e)
        {
            filterMode = "uninstalled";
            RefreshGames();
        }

        // EN-TETE : titre de la vue, nombre de jeux, message si la liste est vide
        private void UpdateHeader(List<Game> visibleGames)
        {
            if (ViewTitle == null)
                return;

            string search = SearchBox?.Text.Trim() ?? "";
            string platform = filterMode.StartsWith("platform:") ? filterMode.Substring("platform:".Length) : "";

            ViewTitle.Text = filterMode switch
            {
                "favorites" => "Favoris",
                "installed" => "Jeux installés",
                "uninstalled" => "Jeux non installés",
                "all" => "Tous les jeux",
                _ => platform
            };

            int count = visibleGames.Count;
            GameCountText.Text = count + (count > 1 ? " jeux" : " jeu") +
                                 (search != "" ? " pour « " + search + " »" : "");

            SearchPlaceholder.Visibility = search == "" ? Visibility.Visible : Visibility.Collapsed;

            // Message quand il n'y a rien à afficher
            EmptyState.Visibility = count == 0 ? Visibility.Visible : Visibility.Collapsed;

            if (count > 0)
                return;

            if (games.Count == 0)
            {
                EmptyTitle.Text = "Ta bibliothèque est vide";
                EmptyText.Text = "Clique sur « Importer mes jeux » pour ajouter automatiquement tes jeux installés, " +
                                 "ou sur « Ajouter un jeu » pour en choisir un toi-même.";
            }
            else if (search != "")
            {
                EmptyTitle.Text = "Aucun résultat";
                EmptyText.Text = "Aucun jeu ne correspond à « " + search + " ».";
            }
            else if (filterMode == "favorites")
            {
                EmptyTitle.Text = "Aucun favori";
                EmptyText.Text = "Clique sur l'étoile ☆ d'un jeu pour l'ajouter à tes favoris.";
            }
            else if (filterMode == "installed")
            {
                EmptyTitle.Text = "Aucun jeu installé";
                EmptyText.Text = "Clique sur « Importer mes jeux » pour retrouver tes jeux installés.";
            }
            else if (filterMode == "uninstalled")
            {
                EmptyTitle.Text = "Aucun jeu non installé";
                EmptyText.Text = "Ajoute un jeu que tu veux installer plus tard avec « + Jeu non installé ».";
            }
            else
            {
                EmptyTitle.Text = "Aucun jeu " + platform;
                EmptyText.Text = "Aucun jeu de cette plateforme n'est installé sur ce PC. " +
                                 "Installe un jeu puis clique sur « Importer mes jeux ».";
            }
        }

        // BANDEAU "REPRENDRE" : le dernier jeu lancé
        private void UpdateHero()
        {
            if (HeroBanner == null)
                return;

            Game? lastGame = games
                .Where(g => g.IsInstalled && g.LastPlayed != null)
                .OrderByDescending(g => g.LastPlayed)
                .FirstOrDefault();

            bool show = lastGame != null &&
                        filterMode == "all" &&
                        string.IsNullOrWhiteSpace(SearchBox?.Text);

            HeroBanner.Visibility = show ? Visibility.Visible : Visibility.Collapsed;

            if (!show || lastGame == null)
                return;

            ImageSource? cover = CoverImageConverter.Load(lastGame.CoverPath);

            HeroCover.ImageSource = cover;
            HeroBackground.ImageSource = cover;
            HeroTitle.Text = lastGame.Name;
            HeroInfo.Text = lastGame.Platform + "   •   " + lastGame.PlayInfoLabel;
            HeroPlayButton.Tag = lastGame;
        }

        // MENU DE GAUCHE : surligne le filtre actif et affiche les plateformes
        private static readonly SolidColorBrush activeBackground = new SolidColorBrush(Color.FromRgb(36, 38, 54));
        private static readonly SolidColorBrush inactiveBackground = new SolidColorBrush(Color.FromRgb(29, 32, 44));
        private static readonly SolidColorBrush normalText = new SolidColorBrush(Color.FromRgb(197, 199, 213));
        private static readonly SolidColorBrush dimText = new SolidColorBrush(Color.FromRgb(85, 89, 109));
        private static readonly SolidColorBrush countText = new SolidColorBrush(Color.FromRgb(116, 120, 141));

        private void UpdateSidebar()
        {
            if (PlatformList == null || AllButton == null)
                return;

            // Boutons de la bibliothèque
            (Button button, string mode)[] libraryButtons =
            {
                (AllButton, "all"),
                (FavoritesButton, "favorites"),
                (InstalledButton, "installed"),
                (UninstalledButton, "uninstalled")
            };

            foreach (var (button, mode) in libraryButtons)
            {
                bool active = filterMode == mode;
                button.Background = active ? activeBackground : inactiveBackground;
                button.Foreground = active ? Brushes.White : normalText;
            }

            // Boutons des plateformes, avec le nombre de jeux
            PlatformList.Children.Clear();

            foreach (string platform in Platforms.All)
            {
                int count = games.Count(g => Platforms.Normalize(g.Platform) == platform);
                bool active = filterMode == "platform:" + platform;

                TextBlock dot = new TextBlock
                {
                    Text = "●",
                    Margin = new Thickness(0, 0, 12, 0),
                    Foreground = count > 0 ? normalText : dimText
                };

                if (active)
                    dot.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");

                TextBlock counter = new TextBlock
                {
                    Text = count.ToString(),
                    Foreground = countText,
                    FontWeight = FontWeights.Normal
                };
                DockPanel.SetDock(counter, Dock.Right);

                DockPanel content = new DockPanel { LastChildFill = true };
                content.Children.Add(counter);
                content.Children.Add(dot);
                content.Children.Add(new TextBlock { Text = platform });

                Button button = new Button
                {
                    Content = content,
                    Tag = platform,
                    Height = 38,
                    Margin = new Thickness(0, 0, 0, 4),
                    Padding = new Thickness(12, 0, 12, 0),
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    Background = active ? activeBackground : Brushes.Transparent,
                    Foreground = active ? Brushes.White : (count > 0 ? normalText : dimText)
                };

                button.Click += Platform_Click;
                PlatformList.Children.Add(button);
            }
        }

        // FILTRE PAR PLATEFORME
        private void Platform_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string platform)
            {
                filterMode = "platform:" + platform;
                RefreshGames();
            }
        }

        // TRI
        private void SelectSortMode(string mode)
        {
            foreach (ComboBoxItem item in SortBox.Items)
            {
                if ((item.Tag as string) == mode)
                {
                    SortBox.SelectedItem = item;
                    break;
                }
            }

            if (SortBox.SelectedItem == null)
                SortBox.SelectedIndex = 0;

            sortMode = (SortBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "name";
            sortReady = true;
        }

        private void SortBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Ignore les changements pendant le démarrage de la fenêtre
            if (!sortReady)
                return;

            sortMode = (SortBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "name";

            // On retient le choix pour le prochain lancement
            NexusSettings settings = NexusSettings.Load();
            settings.SortMode = sortMode;
            settings.Save();

            RefreshGames();
        }

        // RECHERCHE
        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            RefreshGames();
        }

        // AFFICHAGE
        private void RefreshGames()
        {
            if (GamesList == null)
                return;

            IEnumerable<Game> filtered = games;

            switch (filterMode)
            {
                case "favorites":
                    filtered = filtered.Where(g => g.Favorite);
                    break;

                case "installed":
                    filtered = filtered.Where(g => g.IsInstalled);
                    break;

                case "uninstalled":
                    filtered = filtered.Where(g => !g.IsInstalled);
                    break;

                default:
                    // filtre par plateforme, ex : "platform:Steam"
                    if (filterMode.StartsWith("platform:"))
                    {
                        string platform = filterMode.Substring("platform:".Length);
                        filtered = filtered.Where(g => Platforms.Normalize(g.Platform) == platform);
                    }
                    break;
            }

            if (SearchBox != null)
            {
                string search = SearchBox.Text.Trim().ToLower();

                if (!string.IsNullOrWhiteSpace(search))
                {
                    filtered = filtered.Where(g =>
                        g.Name.ToLower().Contains(search) ||
                        g.Platform.ToLower().Contains(search));
                }
            }

            filtered = sortMode switch
            {
                "name_desc" => filtered.OrderByDescending(g => g.Name, StringComparer.CurrentCultureIgnoreCase),
                "recent" => filtered.OrderByDescending(g => g.LastPlayed ?? DateTime.MinValue)
                                    .ThenBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase),
                "playtime" => filtered.OrderByDescending(g => g.PlayTimeSeconds)
                                      .ThenBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase),
                "platform" => filtered.OrderBy(g => g.Platform, StringComparer.CurrentCultureIgnoreCase)
                                      .ThenBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase),
                "added" => filtered.Reverse(),
                _ => filtered.OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase)
            };

            List<Game> visibleGames = filtered.ToList();
            GamesList.ItemsSource = visibleGames;

            UpdateSidebar();
            UpdateHeader(visibleGames);
            UpdateHero();
        }

        // SAUVEGARDE
        private void SaveGames()
        {
            try
            {
                Directory.CreateDirectory(
                    System.IO.Path.GetDirectoryName(savePath)!);

                string json = JsonSerializer.Serialize(
                    games,
                    new JsonSerializerOptions { WriteIndented = true });

                File.WriteAllText(savePath, json);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur de sauvegarde : " + ex.Message);
            }
        }

        // CHARGEMENT
        private void LoadGames()
        {
            try
            {
                if (File.Exists(savePath))
                {
                    string json = File.ReadAllText(savePath);

                    games = JsonSerializer.Deserialize<List<Game>>(json)
                            ?? new List<Game>();

                    foreach (Game game in games)
                    {
                        if (game.Status == "Installé")
                            game.IsInstalled = true;
                    }
                }
            }
            catch
            {
                games = new List<Game>();
            }
        }
        public void ApplyTheme(string theme)
        {
            Color accentColor = theme switch
            {
                "Bleu" => Color.FromRgb(59, 130, 246),
                "Rouge" => Color.FromRgb(239, 68, 68),
                _ => Color.FromRgb(139, 92, 246)
            };

            // Ressource au niveau de l'application : toutes les fenêtres changent de couleur
            Application.Current.Resources["AccentBrush"] = new SolidColorBrush(accentColor);
        }
    }
}
