using System.Numerics;

namespace OpenTabletDriver.Desktop.Interop.Input
{
    /// <summary>
    /// Holds the pointer at the press point while a button is down, until the pointer has moved
    /// more than <see cref="Radius"/> away from it. After that, positions pass through unchanged
    /// until the next press.
    /// </summary>
    /// <remarks>
    /// On macOS 27.2, a synthetic press followed by repeated small drags does not activate the
    /// clicked app, while the same press with stationary drags does. A pen tip almost always
    /// wobbles a few pixels when it touches the tablet, so without this every pen tap counts as a drag.
    /// </remarks>
    public class DragDeadZone
    {
        private Vector2? _anchor;
        private bool _released;

        public DragDeadZone(float radius)
        {
            Radius = radius;
        }

        public float Radius { get; }

        public void Begin(Vector2 pressPosition)
        {
            _anchor = pressPosition;
            _released = false;
        }

        public void End()
        {
            _anchor = null;
        }

        public Vector2 Apply(Vector2 position)
        {
            if (_anchor is not { } anchor || _released)
                return position;

            if (Vector2.Distance(position, anchor) > Radius)
            {
                _released = true;
                return position;
            }

            return anchor;
        }
    }
}
