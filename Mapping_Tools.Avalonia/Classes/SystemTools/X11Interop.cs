using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Mapping_Tools.Classes.SystemTools {
    [SupportedOSPlatform("linux")]
    internal static class X11Interop {
        private const string LibX11 = "libX11.so.6";

        public static bool IsWayland() {
            var waylandDisplay = Environment.GetEnvironmentVariable("WAYLAND_DISPLAY");
            if (!string.IsNullOrEmpty(waylandDisplay))
                return true;

            var sessionType = Environment.GetEnvironmentVariable("XDG_SESSION_TYPE");
            return string.Equals(sessionType, "wayland", StringComparison.OrdinalIgnoreCase);
        }

        [DllImport(LibX11)]
        public static extern IntPtr XOpenDisplay(string displayName);

        [DllImport(LibX11)]
        public static extern int XCloseDisplay(IntPtr display);

        [DllImport(LibX11)]
        public static extern UIntPtr XDefaultRootWindow(IntPtr display);

        [DllImport(LibX11)]
        public static extern int XFlush(IntPtr display);

        [DllImport(LibX11)]
        public static extern int XFree(IntPtr data);

        [DllImport(LibX11)]
        public static extern UIntPtr XInternAtom(IntPtr display, string atomName, bool onlyIfExists);

        [DllImport(LibX11)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool XQueryPointer(IntPtr display, UIntPtr window,
            out UIntPtr rootReturn, out UIntPtr childReturn,
            out int rootX, out int rootY, out int winX, out int winY, out uint maskReturn);

        [DllImport(LibX11)]
        public static extern int XWarpPointer(IntPtr display, UIntPtr srcWindow, UIntPtr destWindow,
            int srcX, int srcY, uint srcWidth, uint srcHeight, int destX, int destY);

        [DllImport(LibX11)]
        public static extern int XQueryKeymap(IntPtr display, byte[] keysReturn);

        [DllImport(LibX11)]
        public static extern byte XKeysymToKeycode(IntPtr display, nuint keysym);

        [DllImport(LibX11)]
        public static extern int XGetWindowProperty(IntPtr display, UIntPtr window, UIntPtr property,
            IntPtr longOffset, IntPtr longLength, bool delete, UIntPtr requestType,
            out UIntPtr actualTypeReturn, out int actualFormatReturn,
            out UIntPtr nitemsReturn, out UIntPtr bytesAfterReturn, out IntPtr propReturn);

        [DllImport(LibX11)]
        public static extern int XGetGeometry(IntPtr display, UIntPtr drawable, out UIntPtr rootReturn,
            out int x, out int y, out uint width, out uint height, out uint borderWidth, out uint depth);

        [DllImport(LibX11)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool XTranslateCoordinates(IntPtr display, UIntPtr srcWindow, UIntPtr destWindow,
            int srcX, int srcY, out int destX, out int destY, out UIntPtr childReturn);

        [DllImport(LibX11)]
        public static extern int XSetErrorHandler(IntPtr handler);

        public const int ShapeSet = 0;
        public const int ShapeInput = 2;
        public const int Unsorted = 0;

        [DllImport("libXext.so.6")]
        public static extern void XShapeCombineRectangles(IntPtr display, UIntPtr window, int destKind,
            int xOff, int yOff, IntPtr rectangles, int nRects, int op, int ordering);
    }
}
