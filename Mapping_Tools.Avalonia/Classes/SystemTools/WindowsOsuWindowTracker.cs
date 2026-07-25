using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Avalonia;

namespace Mapping_Tools.Classes.SystemTools {
    [SupportedOSPlatform("windows")]
    public class WindowsOsuWindowTracker : IOsuWindowTracker {
        [StructLayout(LayoutKind.Sequential)]
        private struct Rect {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(IntPtr hWnd, out Rect lpRect);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        public bool IsAvailable => true;

        public string UnavailableReason => null;

        private static IntPtr GetHandle(Process osuProcess) {
            var process = osuProcess;
            if (process == null) {
                foreach (var candidate in Process.GetProcessesByName(OsuWindowTracker.OsuProcessName)) {
                    if (candidate.MainWindowHandle != IntPtr.Zero) {
                        process = candidate;
                        break;
                    }
                }
            }

            try {
                return process?.MainWindowHandle ?? IntPtr.Zero;
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
                return IntPtr.Zero;
            }
        }

        public bool TryGetBounds(Process osuProcess, out PixelRect bounds) {
            bounds = default;

            var handle = GetHandle(osuProcess);
            if (handle == IntPtr.Zero)
                return false;

            if (!GetWindowRect(handle, out var rect))
                return false;

            bounds = new PixelRect(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
            return bounds.Width > 0 && bounds.Height > 0;
        }

        public bool TryGetIsActive(Process osuProcess, out bool isActive) {
            isActive = false;

            var handle = GetHandle(osuProcess);
            if (handle == IntPtr.Zero)
                return false;

            isActive = GetForegroundWindow() == handle;
            return true;
        }

        public void Dispose() { }
    }
}
