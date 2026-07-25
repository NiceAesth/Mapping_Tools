using Avalonia.Controls;
using Avalonia.Interactivity;
using Mapping_Tools.Viewmodels;

namespace Mapping_Tools.Components.Dialogs {
    public partial class PatternGalleryCodeImportDialog : Window {
        public PatternCodeImportVm ViewModel => (PatternCodeImportVm) DataContext;

        public PatternGalleryCodeImportDialog() {
            InitializeComponent();
            DataContext = new PatternCodeImportVm();
        }

        public PatternGalleryCodeImportDialog(PatternCodeImportVm viewModel) {
            InitializeComponent();
            DataContext = viewModel;
        }

        private void Accept_Click(object sender, RoutedEventArgs e) {
            Close(true);
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) {
            Close(false);
        }
    }
}
