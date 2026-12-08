using System;
using System.Collections.Generic;
using System.Numerics;
using OpenTabletDriver.Desktop.Interop.Input;
using Xunit;

namespace OpenTabletDriver.Tests
{
    public class DragDeadZoneTest
    {
        private const float Radius = 8;
        private static readonly Vector2 Anchor = new Vector2(100, 100);

        public static TheoryData<string, Vector2[], Vector2[]> Sequences => new()
        {
            {
                "jitter inside the radius is held at the press point",
                new[] { new Vector2(101, 100), new Vector2(99, 101), new Vector2(104, 96) },
                new[] { Anchor, Anchor, Anchor }
            },
            {
                "a point exactly on the radius is still held",
                new[] { new Vector2(108, 100) },
                new[] { Anchor }
            },
            {
                "leaving the radius releases, and the raw position passes through",
                new[] { new Vector2(103, 100), new Vector2(109, 100), new Vector2(110, 101) },
                new[] { Anchor, new Vector2(109, 100), new Vector2(110, 101) }
            },
            {
                "after release, returning inside the radius is not held again",
                new[] { new Vector2(120, 100), new Vector2(101, 100) },
                new[] { new Vector2(120, 100), new Vector2(101, 100) }
            },
            {
                "the radius is measured as a distance, not per axis",
                new[] { new Vector2(106, 106) },
                new[] { new Vector2(106, 106) }
            },
        };

        [Theory, MemberData(nameof(Sequences))]
        public void HoldsPositionUntilPointerLeavesRadius(string description, Vector2[] input, Vector2[] expected)
        {
            _ = description;
            var deadZone = new DragDeadZone(Radius);
            deadZone.Begin(Anchor);

            var actual = new List<Vector2>();
            foreach (var pos in input)
                actual.Add(deadZone.Apply(pos));

            Assert.Equal(expected, actual);
        }

        [Fact]
        public void PassesPositionsThroughWhenNotPressed()
        {
            var deadZone = new DragDeadZone(Radius);
            Assert.Equal(new Vector2(3, 4), deadZone.Apply(new Vector2(3, 4)));

            deadZone.Begin(Anchor);
            deadZone.End();
            Assert.Equal(new Vector2(101, 100), deadZone.Apply(new Vector2(101, 100)));
        }

        [Fact]
        public void BeginRearmsAfterRelease()
        {
            var deadZone = new DragDeadZone(Radius);
            deadZone.Begin(Anchor);
            deadZone.Apply(new Vector2(200, 200));
            deadZone.End();

            var second = new Vector2(300, 300);
            deadZone.Begin(second);
            Assert.Equal(second, deadZone.Apply(new Vector2(302, 301)));
        }

        [Fact]
        public void ZeroRadiusNeverHolds()
        {
            var deadZone = new DragDeadZone(0);
            deadZone.Begin(Anchor);
            Assert.Equal(new Vector2(100.5f, 100), deadZone.Apply(new Vector2(100.5f, 100)));
        }

        [Fact]
        public void PropertyHeldOutputIsAnchorAndReleaseIsPermanent()
        {
            var rng = new Random(5330);
            for (int run = 0; run < 500; run++)
            {
                var anchor = new Vector2(rng.Next(0, 4000), rng.Next(0, 2000));
                var deadZone = new DragDeadZone(Radius);
                deadZone.Begin(anchor);

                var pos = anchor;
                var released = false;
                for (int step = 0; step < 50; step++)
                {
                    pos += new Vector2((float)(rng.NextDouble() * 6 - 3), (float)(rng.NextDouble() * 6 - 3));
                    var output = deadZone.Apply(pos);

                    if (!released && Vector2.Distance(pos, anchor) > Radius)
                        released = true;

                    // While held, the output is exactly the press point; once released, it is exactly the input.
                    Assert.Equal(released ? pos : anchor, output);
                }
            }
        }
    }
}
