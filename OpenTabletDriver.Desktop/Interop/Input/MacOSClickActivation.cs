using System;
using System.Threading.Tasks;
using OpenTabletDriver.Native.OSX;
using OpenTabletDriver.Native.OSX.Input;
using OpenTabletDriver.Plugin;
using static OpenTabletDriver.Native.OSX.ApplicationServices.ApplicationServices;
using static OpenTabletDriver.Native.OSX.CoreFoundation;

namespace OpenTabletDriver.Desktop.Interop.Input
{
    /// <summary>
    /// Activates the app under a synthetic left click through the Accessibility API.
    /// </summary>
    /// <remarks>
    /// On macOS 27, pen clicks posted by the daemon are delivered to the window under the pointer
    /// but often do not activate the app that owns it, even though the same events posted from
    /// another process do (upstream issue #5330). Setting AXFrontmost, AXMain and AXRaise on the
    /// clicked app and window does what the window server would normally do for a click.
    /// </remarks>
    public static class MacOSClickActivation
    {
        private const int kAXErrorSuccess = 0;
        private const float MessagingTimeoutSeconds = 0.25f;

        private static readonly object Gate = new object();
        private static readonly Lazy<Ax> Strings = new Lazy<Ax>(() =>
        {
            // The daemon's executable lives inside OpenTabletDriver.app, so once it starts using the Accessibility
            // API macOS can register it as a second, never-finished launch of the app, bouncing in the Dock.
            // Registering it as a background-only process first prevents that.
            var psn = new ProcessSerialNumber { highLongOfPSN = 0, lowLongOfPSN = kCurrentProcess };
            var err = TransformProcessType(ref psn, kProcessTransformToBackgroundApplication);
            if (err != 0)
                Log.Write("MacOSClickActivation", $"TransformProcessType failed: {err}", LogLevel.Debug);
            return new Ax();
        });
        private static readonly int OwnPid = Environment.ProcessId;

        public static bool ShouldActivateOnPress(CGMouseButton button, bool otherButtonHeld, ulong modifierFlags, Version osVersion)
        {
            if (osVersion.Major < 27)
                return false;
            if (button != CGMouseButton.kCGMouseButtonLeft || otherButtonHeld)
                return false;
            // Cmd-click on a background window is meant to click it without activating its app.
            return (modifierFlags & (ulong)CGEventFlags.kCGEventFlagMaskCommand) == 0;
        }

        public static bool ShouldActivateTarget(int targetPid, int frontmostPid, int ownPid, bool targetHasWindow)
        {
            return targetPid > 0 && targetPid != ownPid && targetPid != frontmostPid && targetHasWindow;
        }

        /// <summary>
        /// Activates the app and window at <paramref name="location"/> (global display coordinates, origin top-left)
        /// on a background thread, so slow Accessibility calls never delay pen input.
        /// </summary>
        public static void ActivateAt(CGPoint location)
        {
            Task.Run(() =>
            {
                try
                {
                    lock (Gate)
                        Activate(location);
                }
                catch (Exception ex)
                {
                    Log.Write("MacOSClickActivation", $"Failed to activate the clicked app: {ex.Message}", LogLevel.Debug);
                }
            });
        }

        private static void Activate(CGPoint location)
        {
            var ax = Strings.Value;
            var systemWide = AXUIElementCreateSystemWide();
            IntPtr element = IntPtr.Zero, window = IntPtr.Zero, focusedApp = IntPtr.Zero, app = IntPtr.Zero;
            try
            {
                AXUIElementSetMessagingTimeout(systemWide, MessagingTimeoutSeconds);

                if (AXUIElementCopyElementAtPosition(systemWide, (float)location.x, (float)location.y, out element) != kAXErrorSuccess)
                    return;
                if (AXUIElementGetPid(element, out var targetPid) != kAXErrorSuccess)
                    return;

                var frontmostPid = 0;
                if (AXUIElementCopyAttributeValue(systemWide, ax.FocusedApplication, out focusedApp) == kAXErrorSuccess)
                    AXUIElementGetPid(focusedApp, out frontmostPid);

                window = FindWindow(element, ax);
                if (!ShouldActivateTarget(targetPid, frontmostPid, OwnPid, window != IntPtr.Zero))
                    return;

                app = AXUIElementCreateApplication(targetPid);
                AXUIElementSetMessagingTimeout(app, MessagingTimeoutSeconds);
                AXUIElementSetAttributeValue(app, ax.Frontmost, kCFBooleanTrue);
                AXUIElementSetAttributeValue(window, ax.Main, kCFBooleanTrue);
                AXUIElementPerformAction(window, ax.Raise);
            }
            finally
            {
                Release(element);
                Release(window);
                Release(focusedApp);
                Release(app);
                Release(systemWide);
            }
        }

        // The window containing the element, or the element itself if it is a window. Returns a +1 reference or IntPtr.Zero.
        private static IntPtr FindWindow(IntPtr element, Ax ax)
        {
            if (AXUIElementCopyAttributeValue(element, ax.Window, out var window) == kAXErrorSuccess && window != IntPtr.Zero)
                return window;

            if (AXUIElementCopyAttributeValue(element, ax.Role, out var role) == kAXErrorSuccess && role != IntPtr.Zero)
            {
                var isWindow = CFEqual(role, ax.WindowRole);
                CFRelease(role);
                if (isWindow)
                {
                    CFRetain(element);
                    return element;
                }
            }

            return IntPtr.Zero;
        }

        private static void Release(IntPtr cf)
        {
            if (cf != IntPtr.Zero)
                CFRelease(cf);
        }

        private sealed class Ax
        {
            public readonly IntPtr FocusedApplication = Create("AXFocusedApplication");
            public readonly IntPtr Window = Create("AXWindow");
            public readonly IntPtr Role = Create("AXRole");
            public readonly IntPtr WindowRole = Create("AXWindow");
            public readonly IntPtr Frontmost = Create("AXFrontmost");
            public readonly IntPtr Main = Create("AXMain");
            public readonly IntPtr Raise = Create("AXRaise");

            // Kept for the life of the process.
            private static IntPtr Create(string s) => CFStringCreateWithCString(IntPtr.Zero, s, kCFStringEncodingUTF8);
        }
    }
}
