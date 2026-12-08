using System;
using System.Runtime.InteropServices;

namespace OpenTabletDriver.Native.OSX.ApplicationServices
{
    public static class ApplicationServices
    {
        private const string libas = "/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices";

        private static IntPtr handle = LibSystem.dlopen(libas, 0);

        public static IntPtr kAXTrustedCheckOptionPrompt = LibSystem.GetConstant(handle, "kAXTrustedCheckOptionPrompt");

        [DllImport(libas)]
        public static extern bool AXIsProcessTrusted();

        [DllImport(libas)]
        public static extern bool AXIsProcessTrustedWithOptions(IntPtr options);

        // Accessibility (HIServices) element API, used to activate apps on behalf of synthetic clicks.

        [DllImport(libas)]
        public static extern IntPtr AXUIElementCreateSystemWide();

        [DllImport(libas)]
        public static extern IntPtr AXUIElementCreateApplication(int pid);

        [DllImport(libas)]
        public static extern int AXUIElementCopyElementAtPosition(IntPtr application, float x, float y, out IntPtr element);

        [DllImport(libas)]
        public static extern int AXUIElementGetPid(IntPtr element, out int pid);

        [DllImport(libas)]
        public static extern int AXUIElementCopyAttributeValue(IntPtr element, IntPtr attribute, out IntPtr value);

        [DllImport(libas)]
        public static extern int AXUIElementSetAttributeValue(IntPtr element, IntPtr attribute, IntPtr value);

        [DllImport(libas)]
        public static extern int AXUIElementPerformAction(IntPtr element, IntPtr action);

        [DllImport(libas)]
        public static extern int AXUIElementSetMessagingTimeout(IntPtr element, float timeoutInSeconds);

        [StructLayout(LayoutKind.Sequential)]
        public struct ProcessSerialNumber
        {
            public uint highLongOfPSN;
            public uint lowLongOfPSN;
        }

        public const uint kCurrentProcess = 2;
        public const uint kProcessTransformToBackgroundApplication = 2;

        [DllImport(libas)]
        public static extern int TransformProcessType(ref ProcessSerialNumber psn, uint transformState);
    }
}
