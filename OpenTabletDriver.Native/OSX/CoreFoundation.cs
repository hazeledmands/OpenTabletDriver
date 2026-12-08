using System;
using System.Runtime.InteropServices;

namespace OpenTabletDriver.Native.OSX
{
    static public class CoreFoundation
    {
        private const string CFLib = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
        private static IntPtr handle = LibSystem.dlopen(CFLib, 0);

        public static IntPtr kCFBooleanTrue = LibSystem.GetConstant(handle, "kCFBooleanTrue");
        public static IntPtr kCFBooleanFalse = LibSystem.GetConstant(handle, "kCFBooleanFalse");

        [DllImport(CFLib)]
        public static extern IntPtr CFDictionaryCreateMutable(IntPtr allocator, long capacity, IntPtr keyCallBacks, IntPtr valueCallBacks);

        [DllImport(CFLib)]
        public static extern void CFDictionaryAddValue(IntPtr theDict, IntPtr key, IntPtr value);

        [DllImport(CFLib)]
        public static extern void CFRelease(IntPtr cf);

        public const uint kCFStringEncodingUTF8 = 0x08000100;

        [DllImport(CFLib)]
        public static extern IntPtr CFRetain(IntPtr cf);

        [DllImport(CFLib)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool CFEqual(IntPtr cf1, IntPtr cf2);

        [DllImport(CFLib)]
        public static extern IntPtr CFStringCreateWithCString(IntPtr allocator, string cStr, uint encoding);
    }
}
