using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Classes.Tools.SnappingTools;

namespace Mapping_Tools.Views.SnappingTools {
    public class OverlayCanvas : Control {
        public event EventHandler<DrawingContext> Draw;

        public bool ShowBorder { get; set; }

        public OverlayCanvas() {
            IsHitTestVisible = false;
            Focusable = false;
        }

        public override void Render(DrawingContext context) {
            if (ShowBorder) {
                const double thickness = 3;
                context.DrawRectangle(null, new Pen(Brushes.GreenYellow, thickness),
                    new Rect(thickness / 2, thickness / 2,
                        Math.Max(0, Bounds.Width - thickness), Math.Max(0, Bounds.Height - thickness)));
            }

            Draw?.Invoke(this, context);
        }
    }

    public class OverlayWindow : Window {
        private readonly OverlayCanvas canvas;
        private bool clickThroughApplied;

        public event EventHandler<DrawingContext> Draw {
            add => canvas.Draw += value;
            remove => canvas.Draw -= value;
        }

        public OverlayWindow() {
            canvas = new OverlayCanvas();

            SystemDecorations = SystemDecorations.None;
            TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent };
            Background = null;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            CanResize = false;
            Focusable = false;
            IsHitTestVisible = false;
            SizeToContent = SizeToContent.Manual;
            Content = canvas;

            Opened += OnOpened;
        }

        public void SetBorder(bool enabled) {
            canvas.ShowBorder = enabled;
            canvas.InvalidateVisual();
        }

        public void InvalidateOverlay() {
            canvas.InvalidateVisual();
        }

        private void OnOpened(object sender, EventArgs e) {
            TryApplyClickThrough();
        }

        public void TryApplyClickThrough() {
            if (clickThroughApplied)
                return;

            try {
                var handle = TryGetPlatformHandle();
                if (handle == null || handle.Handle == IntPtr.Zero)
                    return;

                if (OperatingSystem.IsWindows()) {
                    ClickThrough.ApplyWindows(handle.Handle);
                    clickThroughApplied = true;
                } else if (OperatingSystem.IsMacOS()) {
                    clickThroughApplied = ClickThrough.ApplyMacOs(handle.Handle);
                } else if (OperatingSystem.IsLinux()) {
                    clickThroughApplied = ClickThrough.ApplyX11(handle.Handle);
                }
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
            }
        }
    }

    internal static class ClickThrough {
        private const int GwlExStyle = -20;
        private const int WsExTransparent = 0x00000020;
        private const int WsExLayered = 0x00080000;
        private const int WsExToolWindow = 0x00000080;
        private const int WsExNoActivate = 0x08000000;

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
        private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
        private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "sel_registerName")]
        private static extern IntPtr SelRegisterName(string name);

        [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")]
        private static extern IntPtr MsgSend(IntPtr receiver, IntPtr selector);

        [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")]
        private static extern void MsgSendBool(IntPtr receiver, IntPtr selector, [MarshalAs(UnmanagedType.I1)] bool value);

        [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool MsgSendResponds(IntPtr receiver, IntPtr selector, IntPtr argument);

        public static void ApplyWindows(IntPtr hWnd) {
            if (!OperatingSystem.IsWindows())
                return;

            var style = (long)GetWindowLongPtr(hWnd, GwlExStyle);
            style |= WsExTransparent | WsExLayered | WsExToolWindow | WsExNoActivate;
            SetWindowLongPtr(hWnd, GwlExStyle, (IntPtr)style);
        }

        public static bool ApplyMacOs(IntPtr handle) {
            if (!OperatingSystem.IsMacOS())
                return false;

            var respondsToSelector = SelRegisterName("respondsToSelector:");
            var ignoresMouseEvents = SelRegisterName("setIgnoresMouseEvents:");
            var windowSelector = SelRegisterName("window");

            var target = IntPtr.Zero;

            if (MsgSendResponds(handle, respondsToSelector, ignoresMouseEvents)) {
                target = handle;
            } else if (MsgSendResponds(handle, respondsToSelector, windowSelector)) {
                var window = MsgSend(handle, windowSelector);
                if (window != IntPtr.Zero && MsgSendResponds(window, respondsToSelector, ignoresMouseEvents)) {
                    target = window;
                }
            }

            if (target == IntPtr.Zero)
                return false;

            MsgSendBool(target, ignoresMouseEvents, true);
            return true;
        }

        public static bool ApplyX11(IntPtr windowHandle) {
            if (!OperatingSystem.IsLinux() || X11Interop.IsWayland())
                return false;

            var display = X11Interop.XOpenDisplay(null);
            if (display == IntPtr.Zero)
                return false;

            try {
                X11Interop.XShapeCombineRectangles(display, (UIntPtr)(ulong)(long)windowHandle,
                    X11Interop.ShapeInput, 0, 0, IntPtr.Zero, 0, X11Interop.ShapeSet, X11Interop.Unsorted);
                X11Interop.XFlush(display);
                return true;
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
                return false;
            } finally {
                X11Interop.XCloseDisplay(display);
            }
        }
    }

    public class SnappingToolsOverlay : IDisposable {
        private readonly DispatcherTimer tickTimer;
        private bool isDisposed;
        private bool debugBorder;
        private bool trackingFailed;

        public OverlayWindow OverlayWindow { get; private set; }

        public CoordinateConverter Converter;

        public IOsuWindowTracker Tracker { get; private set; }

        public Process OsuProcess { get; set; }

        public bool TrackingFailed => trackingFailed;

        public SnappingToolsOverlay() {
            tickTimer = new DispatcherTimer(DispatcherPriority.Render) {
                Interval = TimeSpan.FromMilliseconds(1000 / 60d)
            };
            tickTimer.Tick += OnTick;
        }

        public void Initialize(IOsuWindowTracker tracker, Process osuProcess) {
            Tracker = tracker;
            OsuProcess = osuProcess;
            OverlayWindow = new OverlayWindow();
            OverlayWindow.SetBorder(debugBorder);
        }

        public void SetBorder(bool enabled) {
            debugBorder = enabled;
            if (isDisposed) return;
            OverlayWindow?.SetBorder(enabled);
        }

        public void InvalidateOverlay() {
            if (isDisposed) return;
            OverlayWindow?.InvalidateOverlay();
        }

        public void Enable() {
            if (isDisposed) return;
            tickTimer.Start();
        }

        public void Disable() {
            tickTimer.Stop();
        }

        private void OnTick(object sender, EventArgs e) {
            if (isDisposed || OverlayWindow == null || Tracker == null || Converter == null)
                return;

            if (!Tracker.TryGetIsActive(OsuProcess, out var activated)) {
                trackingFailed = true;
                if (OverlayWindow.IsVisible) {
                    OverlayWindow.Hide();
                }
                return;
            }

            trackingFailed = false;

            if (!activated) {
                if (OverlayWindow.IsVisible) {
                    OverlayWindow.Hide();
                }
                return;
            }

            if (!OverlayWindow.IsVisible) {
                OverlayWindow.Show();
                OverlayWindow.TryApplyClickThrough();
            }

            var bounds = Converter.GetEditorBox();

            var topLeft = new Vector2(bounds.Left, bounds.Top);
            var bottomRight = new Vector2(bounds.Right, bounds.Bottom);
            var topLeftDpi = Converter.ToDpi(topLeft);
            var bottomRightDpi = Converter.ToDpi(bottomRight);

            OverlayWindow.Position = new PixelPoint((int)Math.Round(topLeft.X), (int)Math.Round(topLeft.Y));
            OverlayWindow.Width = Math.Max(1, Math.Abs(bottomRightDpi.X - topLeftDpi.X));
            OverlayWindow.Height = Math.Max(1, Math.Abs(bottomRightDpi.Y - topLeftDpi.Y));
        }

        public void Dispose() {
            if (isDisposed) {
                return;
            }

            isDisposed = true;

            try {
                tickTimer.Stop();
                OverlayWindow?.Hide();
                OverlayWindow?.Close();
                OverlayWindow = null;
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
            }
        }
    }
}
