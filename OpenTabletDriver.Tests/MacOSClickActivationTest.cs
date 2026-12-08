using System;
using OpenTabletDriver.Desktop.Interop.Input;
using OpenTabletDriver.Native.OSX.Input;
using Xunit;

namespace OpenTabletDriver.Tests
{
    public class MacOSClickActivationTest
    {
        private const ulong NoFlags = 0;
        private const ulong Command = (ulong)CGEventFlags.kCGEventFlagMaskCommand;
        private const ulong Shift = (ulong)CGEventFlags.kCGEventFlagMaskShift;
        private static readonly Version MacOS27_2 = new Version(27, 2, 1);

        public static TheoryData<string, CGMouseButton, bool, ulong, Version, bool> PressCases => new()
        {
            { "first left press on macOS 27.2", CGMouseButton.kCGMouseButtonLeft, false, NoFlags, MacOS27_2, true },
            { "macOS 27.0 is affected too", CGMouseButton.kCGMouseButtonLeft, false, NoFlags, new Version(27, 0), true },
            { "a later major version stays covered", CGMouseButton.kCGMouseButtonLeft, false, NoFlags, new Version(28, 0), true },
            { "macOS 26 activates normally, leave it alone", CGMouseButton.kCGMouseButtonLeft, false, NoFlags, new Version(26, 7, 2), false },
            { "right click does not activate on macOS", CGMouseButton.kCGMouseButtonRight, false, NoFlags, MacOS27_2, false },
            { "middle click does not activate", CGMouseButton.kCGMouseButtonCenter, false, NoFlags, MacOS27_2, false },
            { "left press while another button is held", CGMouseButton.kCGMouseButtonLeft, true, NoFlags, MacOS27_2, false },
            { "Cmd-click clicks a background window without activating it", CGMouseButton.kCGMouseButtonLeft, false, Command, MacOS27_2, false },
            { "Cmd plus other modifiers still skips", CGMouseButton.kCGMouseButtonLeft, false, Command | Shift, MacOS27_2, false },
            { "Shift-click still activates", CGMouseButton.kCGMouseButtonLeft, false, Shift, MacOS27_2, true },
        };

        [Theory, MemberData(nameof(PressCases))]
        public void ShouldActivateOnPress(string description, CGMouseButton button, bool otherButtonHeld, ulong flags, Version os, bool expected)
        {
            _ = description;
            Assert.Equal(expected, MacOSClickActivation.ShouldActivateOnPress(button, otherButtonHeld, flags, os));
        }

        public static TheoryData<string, int, int, int, bool, bool> TargetCases => new()
        {
            { "background app's window", 200, 100, 50, true, true },
            { "app is already frontmost", 100, 100, 50, true, false },
            { "no window under the point (menu bar, Dock, desktop)", 200, 100, 50, false, false },
            { "our own process", 50, 100, 50, true, false },
            { "hit test found nothing", 0, 100, 50, true, false },
            { "frontmost app unknown still activates the target", 200, 0, 50, true, true },
        };

        [Theory, MemberData(nameof(TargetCases))]
        public void ShouldActivateTarget(string description, int targetPid, int frontmostPid, int ownPid, bool targetHasWindow, bool expected)
        {
            _ = description;
            Assert.Equal(expected, MacOSClickActivation.ShouldActivateTarget(targetPid, frontmostPid, ownPid, targetHasWindow));
        }
    }
}
