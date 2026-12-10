
using System.Windows;
using System.Windows.Controls;

namespace Nexus
{
    public partial class SettingsWindow : Window
    {
        private NexusSettings settings;

        public SettingsWindow()
        {
            InitializeComponent();

            settings = NexusSettings.Load();

            // Affiche la clé déjà enregistrée (sinon elle serait effacée à l'enregistrement)
            ApiKeyBox.Text = settings.SteamGridDBApiKey;

            AutoImportBox.IsChecked = settings.AutoImportOnStartup;
            DownloadCoversBox.IsChecked = settings.DownloadCoversOnline;
            UpdateIgnoredButton();

            ThemeBox.SelectedIndex = settings.Theme switch
            {
                "Violet" => 0,
                "Bleu" => 1,
                "Rouge" => 2,
                _ => 0
            };
        }

        private void SaveSettings_Click(object sender, RoutedEventArgs e)
        {
            settings.SteamGridDBApiKey = ApiKeyBox.Text.Trim();
            settings.AutoImportOnStartup = AutoImportBox.IsChecked == true;
            settings.DownloadCoversOnline = DownloadCoversBox.IsChecked == true;
            settings.Theme = ((ComboBoxItem)ThemeBox.SelectedItem).Content.ToString();
            if (Owner is MainWindow mainWindow)
                mainWindow.ApplyTheme(settings.Theme);
            settings.Save();

            MessageBox.Show(
                "Paramètres enregistrés !",
                "GameNest",
                MessageBoxButton.OK,
                MessageBoxImage.Information
            );

            DialogResult = true;
            Close();
        }

        // JEUX SUPPRIMES (qui ne sont plus importés)
        private void UpdateIgnoredButton()
        {
            int count = settings.IgnoredGameIds.Count;

            ResetIgnoredButton.Content = "Réautoriser les jeux supprimés (" + count + ")";
            ResetIgnoredButton.IsEnabled = count > 0;
        }

        private void ResetIgnored_Click(object sender, RoutedEventArgs e)
        {
            settings.IgnoredGameIds.Clear();
            UpdateIgnoredButton();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
