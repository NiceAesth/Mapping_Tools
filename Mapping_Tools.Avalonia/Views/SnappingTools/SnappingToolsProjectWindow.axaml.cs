using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Mapping_Tools.Classes;
using Mapping_Tools.Classes.Tools.SnappingTools.Serialization;
using Mapping_Tools.Components.Domain;

namespace Mapping_Tools.Views.SnappingTools {
    public partial class SnappingToolsProjectWindow : Window {
        public SnappingToolsProject Project { get; set; }

        public CommandImplementation AddCommand { get; }
        public CommandImplementation RemoveCommand { get; }
        public CommandImplementation DuplicateCommand { get; }
        public CommandImplementation SaveSlotSaveCommand { get; }
        public CommandImplementation SaveSlotLoadCommand { get; }

        public SnappingToolsProjectWindow() : this(new SnappingToolsProject()) { }

        public SnappingToolsProjectWindow(SnappingToolsProject project) {
            InitializeComponent();
            Project = project;
            DataContext = this;

            SaveSlotSaveCommand = new CommandImplementation(o => (o as SnappingToolsSaveSlot)?.Save());
            SaveSlotLoadCommand = new CommandImplementation(o => (o as SnappingToolsSaveSlot)?.Load());
            AddCommand = new CommandImplementation(_ => {
                var newSave = new SnappingToolsSaveSlot { Name = $"Save {Project.SaveSlots.Count + 1}" };
                Project.SaveToSlot(newSave, false);
                newSave.Activate();
                Project.SaveSlots.Add(newSave);
            });
            RemoveCommand = new CommandImplementation(_ => {
                var selected = GetSelectedSaveSlots();

                if (selected.Count == 0 && Project.SaveSlots.Count > 0) {
                    Project.SaveSlots.RemoveAt(Project.SaveSlots.Count - 1);
                    return;
                }

                Project.SaveSlots.RemoveAll(o => selected.Contains(o));
            });
            DuplicateCommand = new CommandImplementation(_ => {
                foreach (var listSelectedItem in GetSelectedSaveSlots()) {
                    var clone = (SnappingToolsSaveSlot)listSelectedItem.Clone();
                    clone.Name += " - Copy";
                    Project.SaveSlots.Insert(Project.SaveSlots.IndexOf(listSelectedItem) + 1, clone);
                }
            });
        }

        private List<SnappingToolsSaveSlot> GetSelectedSaveSlots() {
            return SaveSlotsGrid.SelectedItems?.OfType<SnappingToolsSaveSlot>().ToList() ?? new List<SnappingToolsSaveSlot>();
        }

        private void DebugButton_OnClick(object sender, RoutedEventArgs e) {
            foreach (var saveSlot in Project.SaveSlots) {
                saveSlot.RefreshHotkey();
            }
        }
    }
}
