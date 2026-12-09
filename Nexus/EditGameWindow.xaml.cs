using Microsoft.Win32;
using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace Nexus
{
    // Fenêtre pour modifier un jeu déjà ajouté
    public partial class EditGameWindow : Window
    {
        private readonly Game game;

        // Jaquette choisie, appliquée seulement si on clique sur ENREGISTRER
        private string coverPath;

        public EditGameWindow(Game game)
        {
            InitializeComponent();

            this.game = game;
            coverPath = game.CoverPath;

            SubtitleText.Text = game.Name;
            NameBox.Text = game.Name;
            PathBox.Text = game.Path;
            InstallUrlBox.Text = game.InstallUrl;
            InstalledBox.IsChecked = game.IsInstalled;

            foreach (string platform in Platforms.All)
                PlatformBox.Items.Add(platform);

            PlatformBox.SelectedItem = Platforms.Normalize(game.Platform);

            ShowCover(coverPath);

            Loaded += (s, e) =>
            {
                NameBox.Focus();
                NameBox.SelectAll();
            };
        }

        // Affiche l'image sans bloquer le fichier (pour pouvoir le remplacer ensuite)
        private void ShowCover(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                CoverPreview.Source = null;
                return;
            }

            try
            {
                BitmapImage image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                image.UriSource = new Uri(path);
                image.EndInit();

                CoverPreview.Source = image;
            }
            catch
            {
                CoverPreview.Source = null;
            }
        }

        private void ChooseCover_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Title = "Choisir la jaquette",
                Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.webp"
            };

            if (dialog.ShowDialog() == true)
            {
                coverPath = dialog.FileName;
                ShowCover(coverPath);
            }
        }

        private async void SearchCover_Click(object sender, RoutedEventArgs e)
        {
            NexusSettings settings = NexusSettings.Load();

            SteamGridDBService? service = string.IsNullOrWhiteSpace(settings.SteamGridDBApiKey)
                ? null
                : new SteamGridDBService(settings.SteamGridDBApiKey);

            // On cherche avec le nom tapé dans le champ (pratique si le nom était mal écrit)
            Game search = new Game
            {
                Name = NameBox.Text.Trim(),
                SteamAppId = game.SteamAppId
            };

            if (service == null && string.IsNullOrWhiteSpace(search.SteamAppId))
            {
                MessageBox.Show(
                    "Ajoute ta clé SteamGridDB dans les Paramètres pour rechercher une jaquette.",
                    "GameNest", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            SearchCoverButton.IsEnabled = false;
            SearchCoverButton.Content = "Recherche...";

            try
            {
                string? cover = await MainWindow.FindCoverAsync(search, service);

                if (cover == null)
                {
                    MessageBox.Show("Aucune jaquette trouvée pour « " + search.Name + " ».",
                        "GameNest", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                coverPath = cover;
                ShowCover(coverPath);
            }
            finally
            {
                SearchCoverButton.IsEnabled = true;
                SearchCoverButton.Content = "Rechercher en ligne";
            }
        }

        private void BrowseExe_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Title = "Sélectionner le jeu",
                Filter = "Fichiers exécutables (*.exe)|*.exe"
            };

            if (dialog.ShowDialog() == true)
            {
                PathBox.Text = dialog.FileName;
                InstalledBox.IsChecked = true;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            string name = NameBox.Text.Trim();
            string path = PathBox.Text.Trim();
            bool installed = InstalledBox.IsChecked == true;

            if (name == "")
            {
                MessageBox.Show("Le nom du jeu ne peut pas être vide.", "GameNest");
                return;
            }

            if (installed && path == "")
            {
                MessageBox.Show("Indique le chemin du jeu, ou décoche « Le jeu est installé ».", "GameNest");
                return;
            }

            if (path != game.Path)
            {
                // Les anciens arguments de lancement ne vont pas avec le nouveau chemin
                game.Arguments = "";

                // Nouveau .exe : on met à jour le dossier utilisé pour le temps de jeu
                if (File.Exists(path))
                    game.InstallFolder = Path.GetDirectoryName(path) ?? "";
            }

            game.Name = name;
            game.Platform = PlatformBox.SelectedItem?.ToString() ?? "Autre";
            game.Path = path;
            game.InstallUrl = InstallUrlBox.Text.Trim();
            game.IsInstalled = installed;
            game.Status = installed ? "Installé" : "Non installé";
            game.CoverPath = coverPath;

            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
