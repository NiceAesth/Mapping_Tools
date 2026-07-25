using Avalonia.Controls;
using Avalonia.Interactivity;
using DialogHostAvalonia;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Viewmodels;

namespace Mapping_Tools.Views.HitsoundStudio {
    public partial class HitsoundStudioExportDialog : UserControl {
        public HitsoundStudioVm Settings => (HitsoundStudioVm) DataContext;

        public HitsoundStudioExportDialog(HitsoundStudioVm settings) {
            InitializeComponent();
            DataContext = settings;
        }

        public HitsoundStudioExportDialog() : this(new HitsoundStudioVm()) { }

        private void ExportFolderBrowseButton_OnClick(object sender, RoutedEventArgs e) {
            string path = IOHelper.FolderDialog();
            if (!string.IsNullOrWhiteSpace(path)) {
                ExportFolderBox.Text = path;
                Settings.ExportFolder = path;
            }
        }

        private void Accept_Click(object sender, RoutedEventArgs e) {
            DialogHost.Close("RootDialog", true);
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) {
            DialogHost.Close("RootDialog", false);
        }
    }
}
