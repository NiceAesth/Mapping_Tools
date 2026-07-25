using System;
using System.Diagnostics;
using Avalonia;

namespace Mapping_Tools.Classes.SystemTools {
    public interface IOsuWindowTracker : IDisposable {
        bool IsAvailable { get; }

        string UnavailableReason { get; }

        bool TryGetBounds(Process osuProcess, out PixelRect bounds);

        bool TryGetIsActive(Process osuProcess, out bool isActive);
    }

    public static class OsuWindowTracker {
        public const string OsuProcessName = "osu!";

        public static IOsuWindowTracker Create() {
            try {
                if (OperatingSystem.IsWindows())
                    return new WindowsOsuWindowTracker();

                if (OperatingSystem.IsMacOS())
                    return new MacOsOsuWindowTracker();

                if (OperatingSystem.IsLinux()) {
                    if (X11Interop.IsWayland())
                        return new UnavailableOsuWindowTracker(
                            "The Geometry Dashboard overlay cannot be positioned under Wayland, because Wayland does not let applications query window positions. Run your session under X11/XWayland to use the overlay.");

                    var x11 = new X11OsuWindowTracker();
                    if (x11.IsAvailable)
                        return x11;

                    x11.Dispose();
                    return new UnavailableOsuWindowTracker(
                        "The Geometry Dashboard overlay needs X11 window tracking, but libX11 could not be loaded.");
                }
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
            }

            return new UnavailableOsuWindowTracker(
                "The Geometry Dashboard overlay needs osu! window tracking, which is not available on this platform.");
        }
    }

    public class UnavailableOsuWindowTracker : IOsuWindowTracker {
        public bool IsAvailable => false;

        public string UnavailableReason { get; }

        public UnavailableOsuWindowTracker(string unavailableReason) {
            UnavailableReason = unavailableReason;
        }

        public bool TryGetBounds(Process osuProcess, out PixelRect bounds) {
            bounds = default;
            return false;
        }

        public bool TryGetIsActive(Process osuProcess, out bool isActive) {
            isActive = false;
            return false;
        }

        public void Dispose() { }
    }
}
