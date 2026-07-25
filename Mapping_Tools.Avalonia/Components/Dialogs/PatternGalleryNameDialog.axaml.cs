using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Material.Styles.Assists;

namespace Mapping_Tools.Components.Dialogs {
    public partial class PatternGalleryNameDialog : Window, INotifyPropertyChanged {
        private string value;

        public string Value {
            get => value;
            set {
                if (this.value == value) return;
                this.value = value;
                OnPropertyChanged();
            }
        }

        public PatternGalleryNameDialog() {
            InitializeComponent();
            DataContext = this;
        }

        public PatternGalleryNameDialog(string title, string label, string initialValue) : this() {
            Title = title;
            TextFieldAssist.SetLabel(ValueBox, label);
            Value = initialValue;
        }

        private void Accept_Click(object sender, RoutedEventArgs e) {
            Close(Value ?? string.Empty);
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
