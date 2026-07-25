using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Reflection;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Material.Icons;
using Material.Icons.Avalonia;
using Mapping_Tools.Classes;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Components.Domain;
using Mapping_Tools.Views;
using Mapping_Tools.Views.Preferences;
using Mapping_Tools.Views.Standard;

namespace Mapping_Tools.Viewmodels {
    public class NavigationItem {
        public string Name { get; init; }

        public bool IsSeparator { get; init; }

        public override string ToString() {
            return Name;
        }
    }

    public class MainWindowVm : BindableBase {
        private List<NavigationItem> allItems;

        public ViewCollection Views { get; set; }

        private string header;
        public string Header {
            get => header;
            set => Set(ref header, value);
        }

        private object view;
        public object View {
            get => view;
            set {
                if (Set(ref view, value)) {
                    ViewChanged();
                }
            }
        }

        private bool drawerOpen;
        public bool DrawerOpen {
            get => drawerOpen;
            set => Set(ref drawerOpen, value);
        }

        private string searchKeyword;
        public string SearchKeyword {
            get => searchKeyword;
            set {
                if (Set(ref searchKeyword, value)) {
                    UpdateNavigationItems();
                }
            }
        }

        private ScrollBarVisibility horizontalScrollBarVisibility;
        public ScrollBarVisibility HorizontalContentScrollBarVisibility {
            get => horizontalScrollBarVisibility;
            set => Set(ref horizontalScrollBarVisibility, value);
        }

        private ScrollBarVisibility verticalScrollBarVisibility;
        public ScrollBarVisibility VerticalContentScrollBarVisibility {
            get => verticalScrollBarVisibility;
            set => Set(ref verticalScrollBarVisibility, value);
        }

        private bool projectMenuVisible;
        public bool ProjectMenuVisible {
            get => projectMenuVisible;
            set => Set(ref projectMenuVisible, value);
        }

        private ObservableCollection<MenuItem> projectMenuItems;
        public ObservableCollection<MenuItem> ProjectMenuItems {
            get => projectMenuItems;
            set => Set(ref projectMenuItems, value);
        }

        private ObservableCollection<NavigationItem> navigationItems;
        public ObservableCollection<NavigationItem> NavigationItems {
            get => navigationItems;
            set => Set(ref navigationItems, value);
        }

        private NavigationItem selectedNavigationItem;
        public NavigationItem SelectedNavigationItem {
            get => selectedNavigationItem;
            set {
                if (Set(ref selectedNavigationItem, value) && value != null) {
                    SetCurrentView(value.Name);
                }
            }
        }

        private string currentBeatmaps;
        public string CurrentBeatmaps {
            get => currentBeatmaps;
            set {
                if (Set(ref currentBeatmaps, value)) {
                    RaisePropertyChanged(nameof(CurrentBeatmapsNames));
                    RaisePropertyChanged(nameof(CurrentBeatmapsCount));
                }
            }
        }

        public string CurrentBeatmapsNames =>
            string.IsNullOrEmpty(currentBeatmaps)
                ? string.Empty
                : string.Join(" | ", currentBeatmaps.Split('|').Select(Path.GetFileName));

        public string CurrentBeatmapsCount {
            get {
                int c = string.IsNullOrEmpty(currentBeatmaps) ? 0 : currentBeatmaps.Split('|').Length;
                return c == 1 ? $"({c}) map total" : $"({c}) maps total";
            }
        }

        public MainWindowVm() {
            projectMenuItems = new ObservableCollection<MenuItem>();

            Views = new ViewCollection();

            SetCurrentView(typeof(StandardView));

            OpenNavigationDrawer = new CommandImplementation(_ => {
                DrawerOpen = !DrawerOpen;
            });

            GenerateNavigationItems();
            UpdateNavigationItems();

            DrawerOpen = true;
        }

        public CommandImplementation OpenNavigationDrawer { get; }

        private void GenerateNavigationItems() {
            var defaultItems = new[] { typeof(StandardView), typeof(PreferencesView) }
                .Select(o => new NavigationItem { Name = ViewCollection.GetName(o) });

            var toolItems = ViewCollection.GetAllToolTypes()
                .Where(o => o.GetCustomAttribute<HiddenToolAttribute>() == null &&
                            o != typeof(StandardView) && o != typeof(PreferencesView))
                .OrderBy(ViewCollection.GetName)
                .Select(o => new NavigationItem { Name = ViewCollection.GetName(o) });

            allItems = defaultItems
                .Append(new NavigationItem { IsSeparator = true })
                .Concat(toolItems)
                .ToList();
        }

        private void UpdateNavigationItems() {
            var items = string.IsNullOrWhiteSpace(SearchKeyword)
                ? allItems
                : allItems.Where(o => !o.IsSeparator && o.Name.Contains(SearchKeyword, StringComparison.OrdinalIgnoreCase)).ToList();

            NavigationItems = new ObservableCollection<NavigationItem>(items);
        }

        private void SetCurrentView(string name) {
            if (string.IsNullOrEmpty(name)) return;
            try {
                SetCurrentView(Views.GetView(name));
            } catch (ArgumentException ex) {
                ex.Show();
            }
        }

        private void SetCurrentView(Type type) {
            if (type == null) return;
            try {
                SetCurrentView(Views.GetView(type));
            } catch (ArgumentException ex) {
                ex.Show();
            }
        }

        public void SetCurrentView(object view) {
            if (view == null)
                return;

            var type = view.GetType();

            Header = type.GetCustomAttribute<DontShowTitleAttribute>() == null ? $"Mapping Tools (MTIPC) - {ViewCollection.GetName(type)}" : "Mapping Tools (MTIPC)";

            VerticalContentScrollBarVisibility = type.GetCustomAttribute<VerticalContentScrollAttribute>() != null ?
                ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;

            HorizontalContentScrollBarVisibility = type.GetCustomAttribute<HorizontalContentScrollAttribute>() != null ?
                ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;

            if (View is MappingTool mt) {
                mt.Deactivate();
            }
            if (view is MappingTool nmt) {
                nmt.Activate();
            }

            View = view;
        }

        private void ViewChanged() {
            var isSavable = ProjectManager.IsSavable(View);

            ProjectMenuVisible = false;
            ProjectMenuItems.Clear();

            if (isSavable) {
                ProjectMenuVisible = true;

                ProjectMenuItems.Add(CreateProjectMenuItem("Save project", MaterialIconKind.ContentSave, SaveProject));
                ProjectMenuItems.Add(CreateProjectMenuItem("Load project", MaterialIconKind.Folder, LoadProject));
                ProjectMenuItems.Add(CreateProjectMenuItem("New project", MaterialIconKind.Rocket, NewProject));
            }

            if (View is IHaveExtraProjectMenuItems extraItems) {
                ProjectMenuVisible = true;

                foreach (var item in extraItems.GetMenuItems()) {
                    ProjectMenuItems.Add(item);
                }
            }
        }

        private static MenuItem CreateProjectMenuItem(string header, MaterialIconKind kind, Action action) {
            return new MenuItem {
                Header = header,
                Icon = new MaterialIcon { Kind = kind },
                Command = new CommandImplementation(_ => action())
            };
        }

        private void LoadProject() {
            if (!ProjectManager.IsSavable(View))
                return;
            dynamic data = View;
            ProjectManager.LoadProject(data, true);
        }

        private void SaveProject() {
            if (!ProjectManager.IsSavable(View))
                return;
            dynamic data = View;
            ProjectManager.SaveProjectDialog(data);
        }

        private void NewProject() {
            if (!ProjectManager.IsSavable(View))
                return;
            dynamic data = View;
            ProjectManager.NewProject(data, true);
        }
    }
}
