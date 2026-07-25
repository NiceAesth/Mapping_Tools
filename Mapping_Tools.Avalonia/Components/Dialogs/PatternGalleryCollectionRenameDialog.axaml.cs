using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Mapping_Tools.Components.Dialogs {
    public partial class PatternGalleryCollectionRenameDialog : Window, INotifyPropertyChanged {
        private string newName;
        private string newFolderName;

        public string NewName {
            get => newName;
            set {
                if (newName == value) return;
                newName = value;
                OnPropertyChanged();
            }
        }

        public string NewFolderName {
            get => newFolderName;
            set {
                if (newFolderName == value) return;
                newFolderName = value;
                OnPropertyChanged();
            }
        }

        public PatternGalleryCollectionRenameDialog() {
            InitializeComponent();
            DataContext = this;
        }

        private void Accept_Click(object sender, RoutedEventArgs e) {
            Close(true);
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) {
            Close(false);
        }

        public new event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null) {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
