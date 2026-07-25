using System;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Mapping_Tools.Classes;
using Mapping_Tools.Classes.SystemTools;

namespace Mapping_Tools.Components.Dialogs {
    public partial class BeatmapImportDialog : Window, INotifyPropertyChanged {
        private string path;

        public string Path {
            get => path;
            set {
                if (path == value) return;
                path = value;
                OnPropertyChanged();
            }
        }

        public BeatmapImportDialog() {
            InitializeComponent();
            DataContext = this;
            Path = MainWindow.AppWindow.GetCurrentMaps().FirstOrDefault() ?? "";
        }

        private void BeatmapLoad_Click(object sender, RoutedEventArgs e) {
            try {
                string currentPath = IOHelper.GetCurrentBeatmap();
                if (currentPath != "") {
                    Path = currentPath;
                }
            } catch (Exception ex) {
                ex.Show();
            }
        }

        private void BeatmapBrowse_Click(object sender, RoutedEventArgs e) {
            try {
                string[] paths = IOHelper.BeatmapFileDialog(restore: !SettingsManager.Settings.CurrentBeatmapDefaultFolder);
                if (paths.Length != 0) {
                    Path = paths[0];
                }
            } catch (Exception ex) {
                ex.Show();
            }
        }

        private void Accept_Click(object sender, RoutedEventArgs e) {
            Close(Path);
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) {
            Close(null);
        }

        public new event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null) {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
