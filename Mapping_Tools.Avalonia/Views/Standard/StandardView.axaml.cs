using System.Collections.Generic;
using System.IO;
using Avalonia.Controls;
using Avalonia.Input;
using Mapping_Tools.Classes.SystemTools;

namespace Mapping_Tools.Views.Standard {
    [DontShowTitle]
    public partial class StandardView : UserControl {
        public static readonly string ToolName = "Get started";

        public static readonly string ToolDescription = "";

        public StandardView() {
            InitializeComponent();

            SetRecentList();
        }

        public class RecentItem {
            public string Path { get; set; }

            public string Name => System.IO.Path.GetFileName(Path);

            public string Date { get; set; }
        }

        public void SetRecentList() {
            var items = new List<RecentItem>();
            foreach (string[] s in SettingsManager.GetRecentMaps()) {
                items.Add(new RecentItem { Path = s[0], Date = s[1] });
            }
            RecentList.ItemsSource = items;
        }

        private void RecentList_DoubleTapped(object sender, TappedEventArgs e) {
            var items = new List<string>();
            foreach (var item in RecentList.SelectedItems) {
                if (item is RecentItem recentItem) {
                    items.Add(recentItem.Path);
                }
            }

            if (items.Count > 0) {
                MainWindow.AppWindow.SetCurrentMaps(items.ToArray());
            }
        }
    }
}
