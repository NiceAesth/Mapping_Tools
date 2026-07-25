using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace Mapping_Tools.Classes.SystemTools {
    [SupportedOSPlatform("macos")]
    internal static class MacInterop {
        private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
        private const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";

        public const uint KCFStringEncodingUtf8 = 0x08000100;
        public const nint KCFNumberIntType = 9;
        public const uint KCGWindowListOptionOnScreenOnly = 1;
        public const uint KCGNullWindowId = 0;

        [DllImport(CoreGraphics)]
        public static extern IntPtr CGWindowListCopyWindowInfo(uint option, uint relativeToWindow);

        [DllImport(CoreFoundation)]
        public static extern nint CFArrayGetCount(IntPtr theArray);

        [DllImport(CoreFoundation)]
        public static extern IntPtr CFArrayGetValueAtIndex(IntPtr theArray, nint idx);

        [DllImport(CoreFoundation)]
        public static extern IntPtr CFDictionaryGetValue(IntPtr theDict, IntPtr key);

        [DllImport(CoreFoundation)]
        public static extern IntPtr CFStringCreateWithCString(IntPtr alloc, string cStr, uint encoding);

        [DllImport(CoreFoundation)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool CFStringGetCString(IntPtr theString, byte[] buffer, nint bufferSize, uint encoding);

        [DllImport(CoreFoundation)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool CFNumberGetValue(IntPtr number, nint theType, out int value);

        [DllImport(CoreFoundation)]
        public static extern void CFRelease(IntPtr cf);

        public static IntPtr CreateString(string value) {
            return CFStringCreateWithCString(IntPtr.Zero, value, KCFStringEncodingUtf8);
        }

        public static string GetString(IntPtr cfString) {
            if (cfString == IntPtr.Zero)
                return null;

            var buffer = new byte[1024];
            return CFStringGetCString(cfString, buffer, buffer.Length, KCFStringEncodingUtf8)
                ? Encoding.UTF8.GetString(buffer, 0, Array.IndexOf(buffer, (byte)0) is var end && end >= 0 ? end : buffer.Length)
                : null;
        }

        public static bool TryGetInt(IntPtr cfNumber, out int value) {
            value = 0;
            if (cfNumber == IntPtr.Zero)
                return false;
            CFNumberGetValue(cfNumber, KCFNumberIntType, out value);
            return true;
        }
    }
}
