using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Mapping_Tools.Classes.Tools.SnappingTools;
using Mapping_Tools.Classes.Tools.SnappingTools.DataStructure.RelevantObject;
using Mapping_Tools.Classes.Tools.SnappingTools.Serialization;

namespace Mapping_Tools.Views.SnappingTools {
    public partial class SnappingToolsPreferencesWindow : Window {
        private bool initializing = true;

        public SnappingToolsPreferences Preferences {
            get => (SnappingToolsPreferences)DataContext;
            set => DataContext = value;
        }

        public IEnumerable<DashStylesEnum> DashStyleValues => RelevantObjectPreferences.DashStylesEnumerable;

        public SnappingToolsPreferencesWindow() : this(null) { }

        public SnappingToolsPreferencesWindow(SnappingToolsPreferences preferences) {
            Preferences = (SnappingToolsPreferences)preferences?.Clone() ?? new SnappingToolsPreferences();
            InitializeComponent();

            EverythingToggle.IsChecked = Preferences.KeyDownViewMode.HasFlag(ViewMode.Everything);
            ParentsToggle.IsChecked = Preferences.KeyDownViewMode.HasFlag(ViewMode.Parents);
            DirectParentsToggle.IsChecked = Preferences.KeyDownViewMode.HasFlag(ViewMode.DirectParents);
            ChildrenToggle.IsChecked = Preferences.KeyDownViewMode.HasFlag(ViewMode.Children);
            DirectChildrenToggle.IsChecked = Preferences.KeyDownViewMode.HasFlag(ViewMode.DirectChildren);

            initializing = false;
        }

        private void ApplyButton_Click(object sender, RoutedEventArgs e) {
            Close(true);
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e) {
            Close(false);
        }

        private void KeyDownViewModeToggle_Changed(object sender, RoutedEventArgs e) {
            if (initializing || Preferences == null)
                return;

            var mode = ViewMode.Nothing;

            if (EverythingToggle.IsChecked.GetValueOrDefault())
                mode |= ViewMode.Everything;
            if (ParentsToggle.IsChecked.GetValueOrDefault())
                mode |= ViewMode.Parents;
            if (DirectParentsToggle.IsChecked.GetValueOrDefault())
                mode |= ViewMode.DirectParents;
            if (ChildrenToggle.IsChecked.GetValueOrDefault())
                mode |= ViewMode.Children;
            if (DirectChildrenToggle.IsChecked.GetValueOrDefault())
                mode |= ViewMode.DirectChildren;

            Preferences.KeyDownViewMode = mode;
        }
    }
}
