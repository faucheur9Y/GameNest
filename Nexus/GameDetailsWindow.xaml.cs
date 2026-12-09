using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace Nexus
{
    // Fiche détaillée d'un jeu (ouverte en cliquant sur sa jaquette)
    public partial class GameDetailsWindow : Window
    {
        private readonly Game game;

        // Ce que l'utilisateur a demandé : "play", "edit" ou "" (rien)
        public string RequestedAction { get; private set; } = "";

        // Vrai si le jeu a été modifié (favori) et doit être sauvegardé
        public bool Changed { get; private set; }

        public GameDetailsWindow(Game game)
        {
            InitializeComponent();

            this.game = game;

            ImageSource? cover = CoverImageConverter.Load(game.CoverPath);
            CoverImage.ImageSource = cover;
            BackgroundCover.ImageSource = cover;
            InitialsText.Text = game.Initials;

            NameText.Text = game.Name;
            PlatformText.Text = game.Platform.ToUpper();
            NotInstalledBadge.Visibility = game.IsInstalled ? Visibility.Collapsed : Visibility.Visible;

            PlayButton.Content = game.IsInstalled ? "▶   JOUER" : "↓   INSTALLER";
            UpdateFavoriteButton();

            // STATISTIQUES
            PlayTimeText.Text = FormatPlayTime(game.PlayTimeSeconds);
            LastPlayedText.Text = game.LastPlayed == null
                ? "Jamais"
                : FormatDate(game.LastPlayed.Value);
            AddedText.Text = game.AddedDate == null
                ? "Inconnu"
                : game.AddedDate.Value.ToString("dd/MM/yyyy");
            StatusText.Text = game.IsInstalled ? "Installé" : "Non installé";

            // INFOS
            FolderBox.Text = game.InstallFolder != "" ? game.InstallFolder : "Inconnu";
            LaunchBox.Text = game.IsInstalled
                ? (game.Path + " " + game.Arguments).Trim()
                : (game.InstallUrl != "" ? game.InstallUrl : "Aucun lien d'installation");

            OpenFolderButton.IsEnabled = Directory.Exists(game.InstallFolder);
        }

        private static string FormatPlayTime(long seconds)
        {
            long minutes = seconds / 60;

            if (minutes == 0)
                return seconds > 0 ? "< 1 min" : "0 min";

            if (minutes < 60)
                return minutes + " min";

            return (minutes / 60) + " h " + (minutes % 60).ToString("00");
        }

        private static string FormatDate(DateTime date)
        {
            int days = (DateTime.Today - date.Date).Days;

            return days switch
            {
                0 => "Aujourd'hui",
                1 => "Hier",
                < 7 => "Il y a " + days + " jours",
                _ => date.ToString("dd/MM/yyyy")
            };
        }

        private void UpdateFavoriteButton()
        {
            FavoriteButton.Content = game.Favorite ? "★   Favori" : "☆   Ajouter aux favoris";
            FavoriteButton.Foreground = game.Favorite
                ? new SolidColorBrush(Color.FromRgb(251, 191, 36))
                : Brushes.White;
        }

        private void Play_Click(object sender, RoutedEventArgs e)
        {
            RequestedAction = "play";
            Close();
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            RequestedAction = "edit";
            Close();
        }

        private void Favorite_Click(object sender, RoutedEventArgs e)
        {
            game.Favorite = !game.Favorite;
            Changed = true;
            UpdateFavoriteButton();
        }

        private void OpenFolder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = game.InstallFolder,
                    UseShellExecute = true
                });
            }
            catch
            {
                MessageBox.Show("Impossible d'ouvrir le dossier.", "GameNest");
            }
        }
    }
}
