using System;
using System.Diagnostics;
using System.Runtime.Versioning;
using Avalonia;

namespace Mapping_Tools.Classes.SystemTools {
    [SupportedOSPlatform("macos")]
    public class MacOsOsuWindowTracker : IOsuWindowTracker {
        private readonly IntPtr ownerNameKey;
        private readonly IntPtr ownerPidKey;
        private readonly IntPtr boundsKey;
        private readonly IntPtr layerKey;
        private readonly IntPtr xKey;
        private readonly IntPtr yKey;
        private readonly IntPtr widthKey;
        private readonly IntPtr heightKey;

        private bool disposed;

        public bool IsAvailable => true;

        public string UnavailableReason => null;

        public MacOsOsuWindowTracker() {
            ownerNameKey = MacInterop.CreateString("kCGWindowOwnerName");
            ownerPidKey = MacInterop.CreateString("kCGWindowOwnerPID");
            boundsKey = MacInterop.CreateString("kCGWindowBounds");
            layerKey = MacInterop.CreateString("kCGWindowLayer");
            xKey = MacInterop.CreateString("X");
            yKey = MacInterop.CreateString("Y");
            widthKey = MacInterop.CreateString("Width");
            heightKey = MacInterop.CreateString("Height");
        }

        private struct WindowEntry {
            public PixelRect Bounds;
            public int Pid;
        }

        private bool TryFindWindow(Process osuProcess, out WindowEntry entry, out int frontMostPid) {
            entry = default;
            frontMostPid = 0;

            var found = false;
            var bestArea = 0L;

            var targetPid = 0;
            try {
                targetPid = osuProcess?.Id ?? 0;
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
            }

            var windowList = MacInterop.CGWindowListCopyWindowInfo(
                MacInterop.KCGWindowListOptionOnScreenOnly, MacInterop.KCGNullWindowId);

            if (windowList == IntPtr.Zero)
                return false;

            try {
                var count = MacInterop.CFArrayGetCount(windowList);
                var frontMostFound = false;

                for (nint i = 0; i < count; i++) {
                    var window = MacInterop.CFArrayGetValueAtIndex(windowList, i);
                    if (window == IntPtr.Zero)
                        continue;

                    var layer = 0;
                    MacInterop.TryGetInt(MacInterop.CFDictionaryGetValue(window, layerKey), out layer);

                    var pid = 0;
                    MacInterop.TryGetInt(MacInterop.CFDictionaryGetValue(window, ownerPidKey), out pid);

                    if (!frontMostFound && layer == 0) {
                        frontMostFound = true;
                        frontMostPid = pid;
                    }

                    if (layer != 0)
                        continue;

                    var matches = targetPid != 0
                        ? pid == targetPid
                        : string.Equals(MacInterop.GetString(MacInterop.CFDictionaryGetValue(window, ownerNameKey)),
                            OsuWindowTracker.OsuProcessName, StringComparison.Ordinal);

                    if (!matches)
                        continue;

                    var boundsDict = MacInterop.CFDictionaryGetValue(window, boundsKey);
                    if (boundsDict == IntPtr.Zero)
                        continue;

                    MacInterop.TryGetInt(MacInterop.CFDictionaryGetValue(boundsDict, xKey), out var x);
                    MacInterop.TryGetInt(MacInterop.CFDictionaryGetValue(boundsDict, yKey), out var y);
                    MacInterop.TryGetInt(MacInterop.CFDictionaryGetValue(boundsDict, widthKey), out var width);
                    MacInterop.TryGetInt(MacInterop.CFDictionaryGetValue(boundsDict, heightKey), out var height);

                    if (width <= 0 || height <= 0)
                        continue;

                    var area = (long)width * height;
                    if (found && area <= bestArea)
                        continue;

                    bestArea = area;
                    found = true;
                    entry = new WindowEntry {
                        Bounds = new PixelRect(x, y, width, height),
                        Pid = pid
                    };
                }
            } finally {
                MacInterop.CFRelease(windowList);
            }

            return found;
        }

        public bool TryGetBounds(Process osuProcess, out PixelRect bounds) {
            bounds = default;

            try {
                if (!TryFindWindow(osuProcess, out var entry, out _))
                    return false;

                bounds = entry.Bounds;
                return true;
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
                return false;
            }
        }

        public bool TryGetIsActive(Process osuProcess, out bool isActive) {
            isActive = false;

            try {
                if (!TryFindWindow(osuProcess, out var entry, out var frontMostPid))
                    return false;

                isActive = frontMostPid != 0 && frontMostPid == entry.Pid;
                return true;
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
                return false;
            }
        }

        public void Dispose() {
            if (disposed)
                return;

            disposed = true;

            foreach (var key in new[] { ownerNameKey, ownerPidKey, boundsKey, layerKey, xKey, yKey, widthKey, heightKey }) {
                if (key != IntPtr.Zero)
                    MacInterop.CFRelease(key);
            }
        }
    }
}
