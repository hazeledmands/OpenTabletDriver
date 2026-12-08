using System;
using System.Linq;
using System.Numerics;
using OpenTabletDriver.Native.OSX;
using OpenTabletDriver.Native.OSX.Input;
using OpenTabletDriver.Plugin.Platform.Pointer;

namespace OpenTabletDriver.Desktop.Interop.Input.Absolute
{
    using static OSX;

    public class MacOSAbsolutePointer : MacOSVirtualMouse, IAbsolutePointer
    {
        private Vector2 _offset;
        private Vector2? _lastEmittedPos;

        protected override float DragDeadZoneRadius => 8;

        public MacOSAbsolutePointer()
        {
            var virtualScreen = DesktopInterop.VirtualScreen
                                ?? throw new InvalidOperationException("Could not get virtual screen");
            var primary = virtualScreen.Displays.First();
            _offset = primary.Position;
        }

        public void SetPosition(Vector2 pos)
        {
            var newPos = pos - _offset;
            QueuePendingPosition(newPos.X, newPos.Y);
        }

        protected override void SetPendingPosition(IntPtr mouseEvent, float x, float y)
        {
            CGEventSetLocation(mouseEvent, new CGPoint(x, y));
            // Delta is measured between posted locations, so a position held by the drag dead zone reports no movement.
            var pos = new Vector2(x, y);
            if (_lastEmittedPos is { } last)
            {
                CGEventSetDoubleValueField(mouseEvent, CGEventField.mouseEventDeltaX, pos.X - last.X);
                CGEventSetDoubleValueField(mouseEvent, CGEventField.mouseEventDeltaY, pos.Y - last.Y);
            }
            _lastEmittedPos = pos;
        }

        protected override void QueuePendingPositionFromSystem()
        {
            var eventRef = CGEventCreate(IntPtr.Zero);
            var pos = CGEventGetLocation(eventRef);
            CFRelease(eventRef);
            QueuePendingPosition((float)pos.x, (float)pos.y);
        }

        protected override void ResetPendingPosition(IntPtr mouseEvent)
        {
            _lastEmittedPos = null;
        }
    }
}
