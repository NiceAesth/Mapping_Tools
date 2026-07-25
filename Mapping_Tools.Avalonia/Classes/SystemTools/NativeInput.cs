using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Mapping_Tools.Classes.MathUtil;

namespace Mapping_Tools.Classes.SystemTools {
    public static class NativeInput {
        public static bool IsSupported =>
            OperatingSystem.IsWindows() ||
            OperatingSystem.IsMacOS() ||
            (OperatingSystem.IsLinux() && X11Input.IsAvailable);

        public static bool TryGetCursorPosition(out Vector2 position) {
            position = Vector2.Zero;

            try {
                if (OperatingSystem.IsWindows()) {
                    if (!WindowsInput.GetCursorPos(out var point))
                        return false;
                    position = new Vector2(point.X, point.Y);
                    return true;
                }

                if (OperatingSystem.IsMacOS())
                    return MacInput.TryGetCursorPosition(out position);

                if (OperatingSystem.IsLinux())
                    return X11Input.TryGetCursorPosition(out position);
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
            }

            return false;
        }

        public static bool TrySetCursorPosition(Vector2 position) {
            try {
                if (OperatingSystem.IsWindows())
                    return WindowsInput.SetCursorPos((int)Math.Round(position.X), (int)Math.Round(position.Y));

                if (OperatingSystem.IsMacOS())
                    return MacInput.TrySetCursorPosition(position);

                if (OperatingSystem.IsLinux())
                    return X11Input.TrySetCursorPosition(position);
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
            }

            return false;
        }

        public static bool IsLeftMouseButtonDown() {
            try {
                if (OperatingSystem.IsWindows())
                    return (WindowsInput.GetAsyncKeyState(WindowsInput.VkLButton) & 0x8000) != 0;

                if (OperatingSystem.IsMacOS())
                    return MacInput.IsMouseButtonDown(0);

                if (OperatingSystem.IsLinux())
                    return X11Input.IsLeftMouseButtonDown();
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
            }

            return false;
        }

        public static bool IsKeyDown(Keys key) {
            if (key == Keys.None)
                return false;

            try {
                if (OperatingSystem.IsWindows()) {
                    var vk = KeyCodes.ToVirtualKey(key);
                    return vk != 0 && (WindowsInput.GetAsyncKeyState(vk) & 0x8000) != 0;
                }

                if (OperatingSystem.IsMacOS()) {
                    var code = KeyCodes.ToMacKeyCode(key);
                    return code >= 0 && MacInput.IsKeyDown((ushort)code);
                }

                if (OperatingSystem.IsLinux()) {
                    var keysym = KeyCodes.ToX11Keysym(key);
                    return keysym != 0 && X11Input.IsKeyDown(keysym);
                }
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
            }

            return false;
        }

        public static bool IsHotkeyDown(Hotkey hotkey) {
            if (hotkey == null || hotkey.Key == Keys.None)
                return false;
            if (!IsKeyDown(hotkey.Key))
                return false;
            if (hotkey.Modifiers.HasFlag(KeyModifiers.Alt) != (IsKeyDown(Keys.LeftAlt) || IsKeyDown(Keys.RightAlt)))
                return false;
            if (hotkey.Modifiers.HasFlag(KeyModifiers.Control) != (IsKeyDown(Keys.LeftCtrl) || IsKeyDown(Keys.RightCtrl)))
                return false;
            if (hotkey.Modifiers.HasFlag(KeyModifiers.Shift) != (IsKeyDown(Keys.LeftShift) || IsKeyDown(Keys.RightShift)))
                return false;
            return hotkey.Modifiers.HasFlag(KeyModifiers.Windows) == (IsKeyDown(Keys.LWin) || IsKeyDown(Keys.RWin));
        }

        internal static class KeyCodes {
            public static int ToVirtualKey(Keys key) {
                if (key >= Keys.A && key <= Keys.Z)
                    return 0x41 + (key - Keys.A);
                if (key >= Keys.D0 && key <= Keys.D9)
                    return 0x30 + (key - Keys.D0);
                if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
                    return 0x60 + (key - Keys.NumPad0);
                if (key >= Keys.F1 && key <= Keys.F24)
                    return 0x70 + (key - Keys.F1);

                return key switch {
                    Keys.Cancel => 0x03,
                    Keys.Back => 0x08,
                    Keys.Tab => 0x09,
                    Keys.Clear => 0x0C,
                    Keys.Enter => 0x0D,
                    Keys.Pause => 0x13,
                    Keys.CapsLock => 0x14,
                    Keys.Escape => 0x1B,
                    Keys.Space => 0x20,
                    Keys.PageUp => 0x21,
                    Keys.PageDown => 0x22,
                    Keys.End => 0x23,
                    Keys.Home => 0x24,
                    Keys.Left => 0x25,
                    Keys.Up => 0x26,
                    Keys.Right => 0x27,
                    Keys.Down => 0x28,
                    Keys.Select => 0x29,
                    Keys.Print => 0x2A,
                    Keys.Execute => 0x2B,
                    Keys.PrintScreen => 0x2C,
                    Keys.Insert => 0x2D,
                    Keys.Delete => 0x2E,
                    Keys.Help => 0x2F,
                    Keys.LWin => 0x5B,
                    Keys.RWin => 0x5C,
                    Keys.Apps => 0x5D,
                    Keys.Sleep => 0x5F,
                    Keys.Multiply => 0x6A,
                    Keys.Add => 0x6B,
                    Keys.Separator => 0x6C,
                    Keys.Subtract => 0x6D,
                    Keys.Decimal => 0x6E,
                    Keys.Divide => 0x6F,
                    Keys.NumLock => 0x90,
                    Keys.Scroll => 0x91,
                    Keys.LeftShift => 0xA0,
                    Keys.RightShift => 0xA1,
                    Keys.LeftCtrl => 0xA2,
                    Keys.RightCtrl => 0xA3,
                    Keys.LeftAlt => 0xA4,
                    Keys.RightAlt => 0xA5,
                    Keys.BrowserBack => 0xA6,
                    Keys.BrowserForward => 0xA7,
                    Keys.BrowserRefresh => 0xA8,
                    Keys.BrowserStop => 0xA9,
                    Keys.BrowserSearch => 0xAA,
                    Keys.BrowserFavorites => 0xAB,
                    Keys.BrowserHome => 0xAC,
                    Keys.VolumeMute => 0xAD,
                    Keys.VolumeDown => 0xAE,
                    Keys.VolumeUp => 0xAF,
                    Keys.MediaNextTrack => 0xB0,
                    Keys.MediaPreviousTrack => 0xB1,
                    Keys.MediaStop => 0xB2,
                    Keys.MediaPlayPause => 0xB3,
                    Keys.LaunchMail => 0xB4,
                    Keys.SelectMedia => 0xB5,
                    Keys.LaunchApplication1 => 0xB6,
                    Keys.LaunchApplication2 => 0xB7,
                    Keys.OemSemicolon => 0xBA,
                    Keys.OemPlus => 0xBB,
                    Keys.OemComma => 0xBC,
                    Keys.OemMinus => 0xBD,
                    Keys.OemPeriod => 0xBE,
                    Keys.OemQuestion => 0xBF,
                    Keys.OemTilde => 0xC0,
                    Keys.OemOpenBrackets => 0xDB,
                    Keys.OemPipe => 0xDC,
                    Keys.OemCloseBrackets => 0xDD,
                    Keys.OemQuotes => 0xDE,
                    Keys.Oem8 => 0xDF,
                    Keys.Oem102 => 0xE2,
                    _ => 0
                };
            }

            public static int ToMacKeyCode(Keys key) {
                return key switch {
                    Keys.A => 0x00,
                    Keys.S => 0x01,
                    Keys.D => 0x02,
                    Keys.F => 0x03,
                    Keys.H => 0x04,
                    Keys.G => 0x05,
                    Keys.Z => 0x06,
                    Keys.X => 0x07,
                    Keys.C => 0x08,
                    Keys.V => 0x09,
                    Keys.B => 0x0B,
                    Keys.Q => 0x0C,
                    Keys.W => 0x0D,
                    Keys.E => 0x0E,
                    Keys.R => 0x0F,
                    Keys.Y => 0x10,
                    Keys.T => 0x11,
                    Keys.D1 => 0x12,
                    Keys.D2 => 0x13,
                    Keys.D3 => 0x14,
                    Keys.D4 => 0x15,
                    Keys.D6 => 0x16,
                    Keys.D5 => 0x17,
                    Keys.OemPlus => 0x18,
                    Keys.D9 => 0x19,
                    Keys.D7 => 0x1A,
                    Keys.OemMinus => 0x1B,
                    Keys.D8 => 0x1C,
                    Keys.D0 => 0x1D,
                    Keys.OemCloseBrackets => 0x1E,
                    Keys.O => 0x1F,
                    Keys.U => 0x20,
                    Keys.OemOpenBrackets => 0x21,
                    Keys.I => 0x22,
                    Keys.P => 0x23,
                    Keys.Enter => 0x24,
                    Keys.L => 0x25,
                    Keys.J => 0x26,
                    Keys.OemQuotes => 0x27,
                    Keys.K => 0x28,
                    Keys.OemSemicolon => 0x29,
                    Keys.OemPipe => 0x2A,
                    Keys.OemComma => 0x2B,
                    Keys.OemQuestion => 0x2C,
                    Keys.N => 0x2D,
                    Keys.M => 0x2E,
                    Keys.OemPeriod => 0x2F,
                    Keys.Tab => 0x30,
                    Keys.Space => 0x31,
                    Keys.OemTilde => 0x32,
                    Keys.Back => 0x33,
                    Keys.Escape => 0x35,
                    Keys.LWin => 0x37,
                    Keys.RWin => 0x36,
                    Keys.LeftShift => 0x38,
                    Keys.CapsLock => 0x39,
                    Keys.LeftAlt => 0x3A,
                    Keys.LeftCtrl => 0x3B,
                    Keys.RightShift => 0x3C,
                    Keys.RightAlt => 0x3D,
                    Keys.RightCtrl => 0x3E,
                    Keys.Decimal => 0x41,
                    Keys.Multiply => 0x43,
                    Keys.Add => 0x45,
                    Keys.Clear => 0x47,
                    Keys.Divide => 0x4B,
                    Keys.Subtract => 0x4E,
                    Keys.NumPad0 => 0x52,
                    Keys.NumPad1 => 0x53,
                    Keys.NumPad2 => 0x54,
                    Keys.NumPad3 => 0x55,
                    Keys.NumPad4 => 0x56,
                    Keys.NumPad5 => 0x57,
                    Keys.NumPad6 => 0x58,
                    Keys.NumPad7 => 0x59,
                    Keys.NumPad8 => 0x5B,
                    Keys.NumPad9 => 0x5C,
                    Keys.F1 => 0x7A,
                    Keys.F2 => 0x78,
                    Keys.F3 => 0x63,
                    Keys.F4 => 0x76,
                    Keys.F5 => 0x60,
                    Keys.F6 => 0x61,
                    Keys.F7 => 0x62,
                    Keys.F8 => 0x64,
                    Keys.F9 => 0x65,
                    Keys.F10 => 0x6D,
                    Keys.F11 => 0x67,
                    Keys.F12 => 0x6F,
                    Keys.F13 => 0x69,
                    Keys.F14 => 0x6B,
                    Keys.F15 => 0x71,
                    Keys.F16 => 0x6A,
                    Keys.F17 => 0x40,
                    Keys.F18 => 0x4F,
                    Keys.F19 => 0x50,
                    Keys.F20 => 0x5A,
                    Keys.Help => 0x72,
                    Keys.Home => 0x73,
                    Keys.PageUp => 0x74,
                    Keys.Delete => 0x75,
                    Keys.End => 0x77,
                    Keys.PageDown => 0x79,
                    Keys.Left => 0x7B,
                    Keys.Right => 0x7C,
                    Keys.Down => 0x7D,
                    Keys.Up => 0x7E,
                    _ => -1
                };
            }

            public static nuint ToX11Keysym(Keys key) {
                if (key >= Keys.A && key <= Keys.Z)
                    return (nuint)(0x61 + (key - Keys.A));
                if (key >= Keys.D0 && key <= Keys.D9)
                    return (nuint)(0x30 + (key - Keys.D0));
                if (key >= Keys.F1 && key <= Keys.F24)
                    return (nuint)(0xFFBE + (key - Keys.F1));
                if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
                    return (nuint)(0xFFB0 + (key - Keys.NumPad0));

                return key switch {
                    Keys.Back => 0xFF08,
                    Keys.Tab => 0xFF09,
                    Keys.Clear => 0xFF0B,
                    Keys.Enter => 0xFF0D,
                    Keys.Pause => 0xFF13,
                    Keys.Scroll => 0xFF14,
                    Keys.Escape => 0xFF1B,
                    Keys.Space => 0x0020,
                    Keys.Home => 0xFF50,
                    Keys.Left => 0xFF51,
                    Keys.Up => 0xFF52,
                    Keys.Right => 0xFF53,
                    Keys.Down => 0xFF54,
                    Keys.PageUp => 0xFF55,
                    Keys.PageDown => 0xFF56,
                    Keys.End => 0xFF57,
                    Keys.Select => 0xFF60,
                    Keys.PrintScreen => 0xFF61,
                    Keys.Execute => 0xFF62,
                    Keys.Insert => 0xFF63,
                    Keys.Help => 0xFF6A,
                    Keys.Multiply => 0xFFAA,
                    Keys.Add => 0xFFAB,
                    Keys.Separator => 0xFFAC,
                    Keys.Subtract => 0xFFAD,
                    Keys.Decimal => 0xFFAE,
                    Keys.Divide => 0xFFAF,
                    Keys.NumLock => 0xFF7F,
                    Keys.LeftShift => 0xFFE1,
                    Keys.RightShift => 0xFFE2,
                    Keys.LeftCtrl => 0xFFE3,
                    Keys.RightCtrl => 0xFFE4,
                    Keys.CapsLock => 0xFFE5,
                    Keys.LeftAlt => 0xFFE9,
                    Keys.RightAlt => 0xFFEA,
                    Keys.LWin => 0xFFEB,
                    Keys.RWin => 0xFFEC,
                    Keys.Apps => 0xFF67,
                    Keys.Delete => 0xFFFF,
                    Keys.OemSemicolon => 0x003B,
                    Keys.OemPlus => 0x003D,
                    Keys.OemComma => 0x002C,
                    Keys.OemMinus => 0x002D,
                    Keys.OemPeriod => 0x002E,
                    Keys.OemQuestion => 0x002F,
                    Keys.OemTilde => 0x0060,
                    Keys.OemOpenBrackets => 0x005B,
                    Keys.OemPipe => 0x005C,
                    Keys.OemCloseBrackets => 0x005D,
                    Keys.OemQuotes => 0x0027,
                    _ => 0
                };
            }
        }

        [SupportedOSPlatform("windows")]
        internal static class WindowsInput {
            public const int VkLButton = 0x01;

            [StructLayout(LayoutKind.Sequential)]
            public struct Point {
                public int X;
                public int Y;
            }

            [DllImport("user32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            public static extern bool GetCursorPos(out Point lpPoint);

            [DllImport("user32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            public static extern bool SetCursorPos(int x, int y);

            [DllImport("user32.dll")]
            public static extern short GetAsyncKeyState(int vKey);
        }

        [SupportedOSPlatform("macos")]
        internal static class MacInput {
            private const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
            private const int HidSystemState = 1;

            [StructLayout(LayoutKind.Sequential)]
            private struct CGPoint {
                public double X;
                public double Y;
            }

            [DllImport(CoreGraphics)]
            private static extern IntPtr CGEventCreate(IntPtr source);

            [DllImport(CoreGraphics)]
            private static extern CGPoint CGEventGetLocation(IntPtr eventRef);

            [DllImport(CoreGraphics)]
            private static extern int CGWarpMouseCursorPosition(CGPoint newCursorPosition);

            [DllImport(CoreGraphics)]
            [return: MarshalAs(UnmanagedType.I1)]
            private static extern bool CGEventSourceKeyState(int stateId, ushort keyCode);

            [DllImport(CoreGraphics)]
            [return: MarshalAs(UnmanagedType.I1)]
            private static extern bool CGEventSourceButtonState(int stateId, uint button);

            [DllImport("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation")]
            private static extern void CFRelease(IntPtr cf);

            public static bool TryGetCursorPosition(out Vector2 position) {
                position = Vector2.Zero;
                var eventRef = CGEventCreate(IntPtr.Zero);
                if (eventRef == IntPtr.Zero)
                    return false;

                try {
                    var point = CGEventGetLocation(eventRef);
                    position = new Vector2(point.X, point.Y);
                    return true;
                } finally {
                    CFRelease(eventRef);
                }
            }

            public static bool TrySetCursorPosition(Vector2 position) {
                return CGWarpMouseCursorPosition(new CGPoint { X = position.X, Y = position.Y }) == 0;
            }

            public static bool IsKeyDown(ushort keyCode) {
                return CGEventSourceKeyState(HidSystemState, keyCode);
            }

            public static bool IsMouseButtonDown(uint button) {
                return CGEventSourceButtonState(HidSystemState, button);
            }
        }

        [SupportedOSPlatform("linux")]
        internal static class X11Input {
            private const int Button1Mask = 1 << 8;

            private static IntPtr display;
            private static bool initialized;
            private static bool available;

            public static bool IsAvailable {
                get {
                    EnsureInitialized();
                    return available;
                }
            }

            private static void EnsureInitialized() {
                if (initialized)
                    return;

                initialized = true;

                if (X11Interop.IsWayland())
                    return;

                try {
                    display = X11Interop.XOpenDisplay(null);
                    available = display != IntPtr.Zero;
                } catch (Exception ex) {
                    Console.WriteLine(ex.Message);
                    available = false;
                }
            }

            public static bool TryGetCursorPosition(out Vector2 position) {
                position = Vector2.Zero;
                if (!IsAvailable)
                    return false;

                var root = X11Interop.XDefaultRootWindow(display);
                if (!X11Interop.XQueryPointer(display, root, out _, out _, out var rootX, out var rootY, out _, out _, out _))
                    return false;

                position = new Vector2(rootX, rootY);
                return true;
            }

            public static bool TrySetCursorPosition(Vector2 position) {
                if (!IsAvailable)
                    return false;

                var root = X11Interop.XDefaultRootWindow(display);
                X11Interop.XWarpPointer(display, UIntPtr.Zero, root, 0, 0, 0, 0,
                    (int)Math.Round(position.X), (int)Math.Round(position.Y));
                X11Interop.XFlush(display);
                return true;
            }

            public static bool IsLeftMouseButtonDown() {
                if (!IsAvailable)
                    return false;

                var root = X11Interop.XDefaultRootWindow(display);
                if (!X11Interop.XQueryPointer(display, root, out _, out _, out _, out _, out _, out _, out var mask))
                    return false;

                return (mask & Button1Mask) != 0;
            }

            public static bool IsKeyDown(nuint keysym) {
                if (!IsAvailable)
                    return false;

                var keyCode = X11Interop.XKeysymToKeycode(display, keysym);
                if (keyCode == 0)
                    return false;

                var keys = new byte[32];
                X11Interop.XQueryKeymap(display, keys);
                return (keys[keyCode / 8] & (1 << (keyCode % 8))) != 0;
            }
        }
    }
}
