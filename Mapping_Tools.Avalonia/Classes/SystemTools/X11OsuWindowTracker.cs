using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Avalonia;

namespace Mapping_Tools.Classes.SystemTools {
    [SupportedOSPlatform("linux")]
    public class X11OsuWindowTracker : IOsuWindowTracker {
        private const int XaCardinal = 6;
        private const int XaWindow = 33;
        private const int AnyPropertyType = 0;

        private IntPtr display;
        private UIntPtr root;
        private UIntPtr netClientList;
        private UIntPtr netWmPid;
        private UIntPtr netActiveWindow;
        private UIntPtr wmClass;
        private bool disposed;

        public bool IsAvailable => display != IntPtr.Zero;

        public string UnavailableReason => IsAvailable
            ? null
            : "The Geometry Dashboard overlay needs X11 window tracking, but no X11 display could be opened.";

        public X11OsuWindowTracker() {
            try {
                display = X11Interop.XOpenDisplay(null);
                if (display == IntPtr.Zero)
                    return;

                root = X11Interop.XDefaultRootWindow(display);
                netClientList = X11Interop.XInternAtom(display, "_NET_CLIENT_LIST", true);
                netWmPid = X11Interop.XInternAtom(display, "_NET_WM_PID", true);
                netActiveWindow = X11Interop.XInternAtom(display, "_NET_ACTIVE_WINDOW", true);
                wmClass = X11Interop.XInternAtom(display, "WM_CLASS", true);
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
                display = IntPtr.Zero;
            }
        }

        private List<UIntPtr> GetClientList() {
            var result = new List<UIntPtr>();

            if (netClientList == UIntPtr.Zero)
                return result;

            if (X11Interop.XGetWindowProperty(display, root, netClientList, IntPtr.Zero, (IntPtr)4096, false,
                    (UIntPtr)XaWindow, out _, out var format, out var nitems, out _, out var prop) != 0)
                return result;

            if (prop == IntPtr.Zero)
                return result;

            try {
                if (format != 32)
                    return result;

                var count = (long)nitems;
                for (long i = 0; i < count; i++) {
                    var value = Marshal.ReadIntPtr(prop, (int)(i * IntPtr.Size));
                    result.Add((UIntPtr)(ulong)(long)value);
                }
            } finally {
                X11Interop.XFree(prop);
            }

            return result;
        }

        private int GetWindowPid(UIntPtr window) {
            if (netWmPid == UIntPtr.Zero)
                return 0;

            if (X11Interop.XGetWindowProperty(display, window, netWmPid, IntPtr.Zero, (IntPtr)1, false,
                    (UIntPtr)XaCardinal, out _, out var format, out var nitems, out _, out var prop) != 0)
                return 0;

            if (prop == IntPtr.Zero)
                return 0;

            try {
                if (format != 32 || (long)nitems < 1)
                    return 0;
                return (int)Marshal.ReadIntPtr(prop);
            } finally {
                X11Interop.XFree(prop);
            }
        }

        private bool HasOsuClass(UIntPtr window) {
            if (wmClass == UIntPtr.Zero)
                return false;

            if (X11Interop.XGetWindowProperty(display, window, wmClass, IntPtr.Zero, (IntPtr)1024, false,
                    (UIntPtr)AnyPropertyType, out _, out var format, out var nitems, out _, out var prop) != 0)
                return false;

            if (prop == IntPtr.Zero)
                return false;

            try {
                if (format != 8)
                    return false;

                var bytes = new byte[(long)nitems];
                Marshal.Copy(prop, bytes, 0, bytes.Length);
                var text = System.Text.Encoding.UTF8.GetString(bytes);
                return text.Contains("osu!", StringComparison.OrdinalIgnoreCase);
            } finally {
                X11Interop.XFree(prop);
            }
        }

        private bool TryGetWindowBounds(UIntPtr window, out PixelRect bounds) {
            bounds = default;

            if (X11Interop.XGetGeometry(display, window, out _, out _, out _,
                    out var width, out var height, out _, out _) == 0)
                return false;

            if (!X11Interop.XTranslateCoordinates(display, window, root, 0, 0, out var absX, out var absY, out _))
                return false;

            if (width == 0 || height == 0)
                return false;

            bounds = new PixelRect(absX, absY, (int)width, (int)height);
            return true;
        }

        private bool TryFindWindow(Process osuProcess, out UIntPtr window, out PixelRect bounds) {
            window = UIntPtr.Zero;
            bounds = default;

            var targetPid = 0;
            try {
                targetPid = osuProcess?.Id ?? 0;
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
            }

            var best = 0L;
            var found = false;

            foreach (var candidate in GetClientList()) {
                var matches = targetPid != 0 ? GetWindowPid(candidate) == targetPid : HasOsuClass(candidate);
                if (!matches)
                    continue;

                if (!TryGetWindowBounds(candidate, out var candidateBounds))
                    continue;

                var area = (long)candidateBounds.Width * candidateBounds.Height;
                if (found && area <= best)
                    continue;

                best = area;
                found = true;
                window = candidate;
                bounds = candidateBounds;
            }

            return found;
        }

        public bool TryGetBounds(Process osuProcess, out PixelRect bounds) {
            bounds = default;

            if (!IsAvailable)
                return false;

            try {
                return TryFindWindow(osuProcess, out _, out bounds);
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
                return false;
            }
        }

        public bool TryGetIsActive(Process osuProcess, out bool isActive) {
            isActive = false;

            if (!IsAvailable || netActiveWindow == UIntPtr.Zero)
                return false;

            try {
                if (!TryFindWindow(osuProcess, out var window, out _))
                    return false;

                if (X11Interop.XGetWindowProperty(display, root, netActiveWindow, IntPtr.Zero, (IntPtr)1, false,
                        (UIntPtr)XaWindow, out _, out var format, out var nitems, out _, out var prop) != 0)
                    return false;

                if (prop == IntPtr.Zero)
                    return false;

                try {
                    if (format != 32 || (long)nitems < 1)
                        return false;

                    var active = (UIntPtr)(ulong)(long)Marshal.ReadIntPtr(prop);
                    isActive = active == window;
                    return true;
                } finally {
                    X11Interop.XFree(prop);
                }
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
                return false;
            }
        }

        public void Dispose() {
            if (disposed)
                return;

            disposed = true;

            if (display == IntPtr.Zero)
                return;

            try {
                X11Interop.XCloseDisplay(display);
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
            }

            display = IntPtr.Zero;
        }
    }
}
