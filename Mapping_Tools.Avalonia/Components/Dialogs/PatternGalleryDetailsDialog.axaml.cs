using Avalonia.Controls;
using Avalonia.Interactivity;
using Mapping_Tools.Viewmodels;

namespace Mapping_Tools.Components.Dialogs {
    public partial class PatternGalleryDetailsDialog : Window {
        public OsuPatternDetailsVm ViewModel => (OsuPatternDetailsVm) DataContext;

        public PatternGalleryDetailsDialog() {
            InitializeComponent();
        }

        public PatternGalleryDetailsDialog(OsuPatternDetailsVm viewModel) {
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
