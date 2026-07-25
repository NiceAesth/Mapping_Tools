using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Mapping_Tools.Classes;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Viewmodels;

namespace Mapping_Tools.Components.Dialogs {
    public partial class PatternGalleryFileImportDialog : Window {
        public PatternFileImportVm ViewModel => (PatternFileImportVm) DataContext;

        public PatternGalleryFileImportDialog() {
            InitializeComponent();
            DataContext = new PatternFileImportVm();
        }

        public PatternGalleryFileImportDialog(PatternFileImportVm viewModel) {
            InitializeComponent();
            DataContext = viewModel;
        }

        private void Browse_Click(object sender, RoutedEventArgs e) {
            try {
                string[] paths = IOHelper.BeatmapFileDialog(restore: !SettingsManager.Settings.CurrentBeatmapDefaultFolder);
                if (paths.Length != 0) {
                    ViewModel.FilePath = paths[0];
                }
            } catch (Exception ex) {
                ex.Show();
            }
        }

        private void Accept_Click(object sender, RoutedEventArgs e) {
            Close(true);
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) {
            Close(false);
        }
    }
}
