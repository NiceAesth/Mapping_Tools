using System;
using System.ComponentModel;
using Mapping_Tools.Annotations;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Classes.SystemTools;
using Newtonsoft.Json;

namespace Mapping_Tools.Classes.Tools.SnappingTools.Serialization {
    public class SnappingToolsSaveSlot : BindableBase, IDisposable {
        private string name;
        private Hotkey projectHotkey;
        [JsonIgnore]
        private readonly string hotkeyHandle;

        public string Name {
            get => name;
            set => Set(ref name, value);
        }

        public Hotkey ProjectHotkey {
            get => projectHotkey;
            set => Set(ref projectHotkey, value);
        }

        [JsonIgnore]
        [CanBeNull]
        public SnappingToolsProject ParentProject { get; set; }

        public SnappingToolsPreferences Preferences { get; set; }

        public SnappingToolsSaveSlot() {
            Preferences = new SnappingToolsPreferences();

            // Setup hotkey stuff
            projectHotkey = new Hotkey(Keys.None, KeyModifiers.None);
            hotkeyHandle = GenerateActiveHotkeyHandle();

            PropertyChanged += OnPropertyChanged;
        }

        public void Save() {
            ParentProject?.SaveToSlot(this);
        }

        public void Load() {
            ParentProject?.LoadFromSlot(this);
        }

        public void RefreshHotkey() {
            CoreHotkeys.RemoveActiveHotkey(hotkeyHandle);
            RegisterHotkey();
        }

        private void RegisterHotkey() {
            CoreHotkeys.AddActiveHotkey(hotkeyHandle, new ActionHotkey(ProjectHotkey, Load));
        }

        private void UnRegisterHotkey() {
            CoreHotkeys.RemoveActiveHotkey(hotkeyHandle);
        }

        private void OnPropertyChanged(object sender, PropertyChangedEventArgs e) {
            if (e.PropertyName != "ProjectHotkey") return;

            CoreHotkeys.ChangeActiveHotkeyHotkey(hotkeyHandle, ProjectHotkey);
        }

        public object Clone() {
            return new SnappingToolsSaveSlot {Name = Name, ProjectHotkey = (Hotkey)ProjectHotkey?.Clone(), Preferences = (SnappingToolsPreferences)Preferences.Clone()};
        }

        public void Dispose() {
            UnRegisterHotkey();
        }

        private static string GenerateActiveHotkeyHandle() {
            var number = RNG.Next();
            while (CoreHotkeys.HasActiveHotkey($"SaveSlot - {number}")) {
                number = RNG.Next();
            }
            return $"SaveSlot - {number}";
        }

        public void Activate() {
            RegisterHotkey();
        }

        public void Deactivate() {
            UnRegisterHotkey();
        }
    }
}
