using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Material.Icons;
using Material.Icons.Avalonia;
using Mapping_Tools.Classes;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Classes.Tools.SnappingTools.DataStructure.RelevantObjectCollection;
using Mapping_Tools.Classes.Tools.SnappingTools.Serialization;
using Mapping_Tools.Components.Domain;
using Mapping_Tools.Viewmodels;

namespace Mapping_Tools.Views.SnappingTools {
    public partial class SnappingToolsView : MappingTool, ISavable<SnappingToolsProject>, IHaveExtraProjectMenuItems {
        public static readonly string ToolName = "Geometry Dashboard";

        public static readonly string ToolDescription =
            $@"Generates and keeps track of a list virtual objects that are geometrically relevant to the objects visible on your screen. Press and hold the Activation Key to let your cursor snap to the closest virtual object.{Environment.NewLine}You must specify your user config file in the Preferences for this tool to function.";

        public SnappingToolsVm ViewModel {
            get => (SnappingToolsVm)DataContext;
            set => DataContext = value;
        }

        public SnappingToolsProjectWindow ProjectWindow;

        public SnappingToolsView() {
            DataContext = new SnappingToolsVm();
            InitializeComponent();
            ProjectManager.LoadProject(this, message: false);
        }

        private async void PreferencesButton_Click(object sender, RoutedEventArgs e) {
            try {
                var preferencesWindow = new SnappingToolsPreferencesWindow(ViewModel.Project.GetCurrentPreferences());
                var result = await preferencesWindow.ShowDialog<bool?>(MainWindow.AppWindow);
                if (result.GetValueOrDefault()) {
                    ViewModel.Project.SetCurrentPreferences(preferencesWindow.Preferences);
                }
            } catch (Exception ex) {
                ex.Show();
            }
        }

        private void ProjectsButton_Click(object sender, RoutedEventArgs e) {
            try {
                if (ProjectWindow == null) {
                    ProjectWindow = new SnappingToolsProjectWindow(ViewModel.GetProject());
                    ProjectWindow.Closed += ProjectWindowOnClosed;
                    ProjectWindow.Show(MainWindow.AppWindow);
                } else {
                    ProjectWindow.Activate();
                }
            } catch (Exception ex) {
                ex.Show();
            }
        }

        private void ProjectWindowOnClosed(object sender, EventArgs e) {
            ProjectWindow = null;
        }

        public SnappingToolsProject GetSaveData() => ViewModel.GetProject();

        public void SetSaveData(SnappingToolsProject saveData) {
            ViewModel.SetProject(saveData);
        }

        public string AutoSavePath => Path.Combine(MainWindow.AppDataPath, "geometrydashboardproject.json");

        public string DefaultSaveFolder => Path.Combine(MainWindow.AppDataPath, "Geometry Dashboard Projects");

        public override void Activate() {
            ViewModel.Activate();
            base.Activate();
        }

        public override void Deactivate() {
            ViewModel.Deactivate();
            base.Deactivate();
        }

        public override void Dispose() {
            ViewModel.Dispose();
            base.Dispose();
        }

        #region IHaveExtraMenuItems members

        public MenuItem[] GetMenuItems() {
            var saveObjects = new MenuItem {
                Header = "_Save virtual objects",
                Icon = new MaterialIcon { Kind = MaterialIconKind.ContentSaveOutline },
                Command = new CommandImplementation(_ => SaveLockedRelevantObjectsToFile())
            };
            ToolTip.SetTip(saveObjects, "Save locked virtual objects to a file.");

            var loadObjects = new MenuItem {
                Header = "_Load virtual objects",
                Icon = new MaterialIcon { Kind = MaterialIconKind.FolderOpenOutline },
                Command = new CommandImplementation(_ => LoadLockedRelevantObjectsFromFile())
            };
            ToolTip.SetTip(loadObjects, "Load locked virtual objects from a save file.");

            return new[] { saveObjects, loadObjects };
        }

        private void SaveLockedRelevantObjectsToFile() {
            try {
                ProjectManager.SaveToolFile(this, ViewModel.GetLockedObjects(), true);

                Task.Factory.StartNew(() => CoreMessages.QueueMessage("Successfully saved locked virtual objects!"));
            } catch (ArgumentException) { } catch (Exception ex) {
                ex.Show();
            }
        }

        private void LoadLockedRelevantObjectsFromFile() {
            try {
                var objects = ProjectManager.LoadToolFile<SnappingToolsProject, RelevantObjectCollection>(this, true);
                ViewModel.SetLockedObjects(objects);

                Task.Factory.StartNew(() => CoreMessages.QueueMessage("Successfully loaded locked virtual objects!"));
            } catch (ArgumentException) { } catch (Exception ex) {
                ex.Show();
            }
        }

        #endregion
    }
}
