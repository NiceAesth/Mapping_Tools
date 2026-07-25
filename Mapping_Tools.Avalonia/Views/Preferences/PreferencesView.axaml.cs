using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Material.Styles.Themes;
using Material.Styles.Themes.Base;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Classes.SystemTools.QuickRun;

namespace Mapping_Tools.Views.Preferences {
    [VerticalContentScroll]
    [HorizontalContentScroll]
    public partial class PreferencesView : UserControl {
        public static readonly string ToolName = "Preferences";

        public static readonly string ToolDescription = "";

        public PreferencesView() {
            InitializeComponent();

            NoneQuickRunBox.ItemsSource = new[] { "<Current Tool>" }.Concat(
                ViewCollection.GetNames(HotkeyManager.GetAllQuickRunTypesWithTargets(SmartQuickRunTargets.NoSelection))).ToArray();
            SingleQuickRunBox.ItemsSource = new[] { "<Current Tool>" }.Concat(
                ViewCollection.GetNames(HotkeyManager.GetAllQuickRunTypesWithTargets(SmartQuickRunTargets.SingleSelection))).ToArray();
            MultipleQuickRunBox.ItemsSource = new[] { "<Current Tool>" }.Concat(
                ViewCollection.GetNames(HotkeyManager.GetAllQuickRunTypesWithTargets(SmartQuickRunTargets.MultipleSelection))).ToArray();

            DataContext = SettingsManager.Settings;
        }

        private void ThemeToggle_IsCheckedChanged(object sender, RoutedEventArgs e) {
            var theme = Application.Current!.LocateMaterialTheme<MaterialTheme>();
            theme.BaseTheme = ThemeToggle.IsChecked == true ? BaseThemeMode.Dark : BaseThemeMode.Light;
        }

        private void Button_LoadGameImport_Click(object sender, RoutedEventArgs e) {
            string path = IOHelper.FolderDialog();
            if (!string.IsNullOrWhiteSpace(path)) {
                SettingsManager.Settings.OsuPath = path;
            }
        }

        private void Button_LoadSongsImport_Click(object sender, RoutedEventArgs e) {
            string path = IOHelper.FolderDialog();
            if (!string.IsNullOrWhiteSpace(path)) {
                SettingsManager.Settings.SongsPath = path;
            }
        }

        private void Button_LoadBackupImport_Click(object sender, RoutedEventArgs e) {
            string path = IOHelper.FolderDialog();
            if (!string.IsNullOrWhiteSpace(path)) {
                SettingsManager.Settings.BackupsPath = path;
            }
        }

        private void Button_LoadConfigImport_Click(object sender, RoutedEventArgs e) {
            string path = IOHelper.ConfigFileDialog(SettingsManager.GetOsuPath());
            if (!string.IsNullOrWhiteSpace(path)) {
                SettingsManager.Settings.OsuConfigPath = path;
            }
        }
    }
}
