using System;
using Mapping_Tools.Classes.SystemTools;

namespace Mapping_Tools.Views.SnappingTools {
    internal static class SnappingToolsHotkeyBridge {
        private static bool installed;

        public static void Install() {
            if (installed)
                return;

            installed = true;

            CoreHotkeys.AddActiveHotkey = (handle, actionHotkey) => {
                var manager = MainWindow.AppWindow?.HotkeyManager;
                if (manager == null)
                    return;

                manager.AddActiveHotkey(handle, actionHotkey);

                if (!manager.HookRunning && actionHotkey?.Hotkey != null && actionHotkey.Hotkey.Key != Keys.None) {
                    try {
                        manager.Start();
                    } catch (Exception ex) {
                        Console.WriteLine(ex.Message);
                    }
                }
            };

            CoreHotkeys.RemoveActiveHotkey = handle => MainWindow.AppWindow?.HotkeyManager?.RemoveActiveHotkey(handle);

            CoreHotkeys.ChangeActiveHotkeyHotkey = (handle, hotkey) =>
                MainWindow.AppWindow?.HotkeyManager?.ChangeActiveHotkeyHotkey(handle, hotkey);

            CoreHotkeys.HasActiveHotkey = handle =>
                MainWindow.AppWindow?.HotkeyManager?.ActiveHotkeys.ContainsKey(handle) ?? false;
        }
    }
}
