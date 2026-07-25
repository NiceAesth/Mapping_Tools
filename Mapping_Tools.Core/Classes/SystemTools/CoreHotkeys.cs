using System;

namespace Mapping_Tools.Classes.SystemTools {
    public static class CoreHotkeys {
        public static Action<string, ActionHotkey> AddActiveHotkey = (handle, actionHotkey) => { };

        public static Action<string> RemoveActiveHotkey = handle => { };

        public static Action<string, Hotkey> ChangeActiveHotkeyHotkey = (handle, hotkey) => { };

        public static Func<string, bool> HasActiveHotkey = handle => false;
    }
}
