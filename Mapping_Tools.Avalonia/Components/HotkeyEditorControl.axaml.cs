using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Hotkey = Mapping_Tools.Classes.SystemTools.Hotkey;
using CoreKeys = Mapping_Tools.Classes.SystemTools.Keys;
using CoreKeyModifiers = Mapping_Tools.Classes.SystemTools.KeyModifiers;

namespace Mapping_Tools.Components {
    public partial class HotkeyEditorControl : UserControl {
        public static readonly StyledProperty<Hotkey> HotkeyProperty =
            AvaloniaProperty.Register<HotkeyEditorControl, Hotkey>(nameof(Hotkey), defaultBindingMode: BindingMode.TwoWay);

        public Hotkey Hotkey {
            get => GetValue(HotkeyProperty);
            set => SetValue(HotkeyProperty, value);
        }

        public HotkeyEditorControl() {
            InitializeComponent();
            HotkeyTextBox.AddHandler(KeyDownEvent, HotkeyTextBox_PreviewKeyDown, RoutingStrategies.Tunnel);
        }

        private void HotkeyTextBox_PreviewKeyDown(object sender, KeyEventArgs e) {
            e.Handled = true;

            var modifiers = e.KeyModifiers;
            var key = e.Key;

            if (modifiers == KeyModifiers.None && IsOneOf(key, Key.Delete, Key.Back, Key.Escape)) {
                Hotkey = null;
                return;
            }

            if (IsOneOf(key,
                Key.LeftCtrl, Key.RightCtrl, Key.LeftAlt, Key.RightAlt,
                Key.LeftShift, Key.RightShift, Key.LWin, Key.RWin,
                Key.Clear, Key.OemClear, Key.Apps)) {
                return;
            }

            Hotkey = new Hotkey(ToKeys(key), ToKeyModifiers(modifiers));
        }

        private static bool IsOneOf(Key key, params Key[] keys) {
            return keys.Contains(key);
        }

        private static CoreKeys ToKeys(Key key) {
            return Enum.IsDefined(typeof(CoreKeys), (int)key) ? (CoreKeys)(int)key : CoreKeys.None;
        }

        private static CoreKeyModifiers ToKeyModifiers(KeyModifiers modifiers) {
            var result = CoreKeyModifiers.None;

            if (modifiers.HasFlag(KeyModifiers.Alt))
                result |= CoreKeyModifiers.Alt;
            if (modifiers.HasFlag(KeyModifiers.Control))
                result |= CoreKeyModifiers.Control;
            if (modifiers.HasFlag(KeyModifiers.Shift))
                result |= CoreKeyModifiers.Shift;
            if (modifiers.HasFlag(KeyModifiers.Meta))
                result |= CoreKeyModifiers.Windows;

            return result;
        }
    }
}
