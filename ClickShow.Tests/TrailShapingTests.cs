using System;
using System.Drawing;
using System.Numerics;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class TrailShapingTests
    {
        private static Vector2 V(TrailVertex p) => new(p.X, p.Y);

        [Theory]
        [InlineData(1)]
        [InlineData(1.25)]
        [InlineData(1.5)]
        [InlineData(2)]
        public void SamePacketsLoseWobbleWithoutMovingTheTipOrSlidingAlongTheStroke(double dpi)
        {
            var motion = new TrailMotion();
            for (int i = 0; i <= 100; i++)
            {
                int y = (int)Math.Round(2 * dpi * Math.Sin(i * Math.PI / 8));
                motion.Push(new Point(-1920 + (int)(4 * i * dpi), y), i * .002, dpi, 1000, .18);
            }
            var tip = new Point(motion.Latest.X + 3, motion.Latest.Y - 1);
            var original = new TrailVertex[TrailFairing.Segments + 1];
            var shaped = new TrailVertex[original.Length];
            Assert.False(motion.Shaping);
            int n = motion.Sample(original, .2, dpi, 240, .18, out var opacity, tip);
            Assert.True(n > 50);
            motion.Shaping = true;
            Assert.Equal(n, motion.Sample(shaped, .2, dpi, 240, .18, out var alpha, tip));
            Assert.Equal(opacity, alpha);
            Assert.Equal(new TrailVertex(tip.X, tip.Y, 0), shaped[0]);
            Assert.Equal(original[n - 1], shaped[n - 1]);
            Assert.True(motion.HeadingPath.SequenceEqual(original.AsSpan(0, n)));

            double before = 0, after = 0;
            for (int i = 1; i < n; i++)
            {
                Assert.Equal(original[i].Fraction, shaped[i].Fraction);
                if (i <= 3 || original[i - 3].Fraction <= .25f) Assert.Equal(original[i], shaped[i]);
                var delta = V(shaped[i]) - V(original[i]);
                Assert.InRange(delta.Length(), 0, 2 * dpi + .001);
                if (i < 12 || i + 12 >= n) continue;
                var tangent = Vector2.Normalize(V(original[i + 12]) - V(original[i - 12]));
                Assert.InRange(Math.Abs(Vector2.Dot(delta, tangent)), 0, .001f);
                if (original[i].Fraction < .45f) continue;
                before += original[i].Y * original[i].Y;
                after += shaped[i].Y * shaped[i].Y;
            }
            Assert.True(after < before * .6);
            motion.Shaping = false;
            Assert.Equal(n, motion.Sample(shaped, .2, dpi, 240, .18, out _, tip));
            Assert.True(original.AsSpan(0, n).SequenceEqual(shaped.AsSpan(0, n)));
        }

        [Theory]
        [InlineData(-1)] // semicircle
        [InlineData(1)]  // S
        public void SustainedBendsKeepBothArcs(int secondSide)
        {
            const int r = 96;
            var trace = new TrailVertex[121];
            for (int i = 0; i < trace.Length; i++)
            {
                double t = (i - 60) * Math.PI / 120;
                int side = i < 60 ? -1 : secondSide;
                trace[i] = new((float)(r * Math.Sin(t)), (float)(side * r * (1 - Math.Cos(t))), 0);
            }
            var original = new TrailVertex[TrailFairing.Segments + 1];
            int n = TrailCurve.Fit(trace, original, new Point(-r, -r), 1, 320);
            var path = new TrailVertex[n];
            TrailFairing.ShapeTail(original.AsSpan(0, n), path, 1);
            Assert.True(n > 70);
            for (int i = 0; i < n; i++)
            {
                var centre = new Vector2(0, path[i].X < 0 ? -r : secondSide * r);
                Assert.InRange(Vector2.Distance(V(path[i]), centre), r - 1.5f, r + .5f);
            }
        }

        [Fact]
        public void RightAngleAndFractionalReversalKeepTheOriginalApexAndEnd()
        {
            TrailVertex[] trace = { new(0, 0, 0), new(120, 0, 0), new(120, 120, 0) };
            var a = new TrailVertex[TrailFairing.Segments + 1];
            var b = new TrailVertex[a.Length];
            int n = TrailCurve.Fit(trace, a, Point.Empty, 1, 240);
            Assert.True(n > 30);
            TrailFairing.ShapeTail(a.AsSpan(0, n), b, 1);
            Assert.Equal(V(a[30]), V(b[30]));

            trace[1] = new(76, 0, 0);
            trace[2] = new(-88, 0, 0);
            n = TrailCurve.Fit(trace, a, Point.Empty, 1, 240);
            Assert.InRange(n, 3, 60);
            TrailFairing.ShapeTail(a.AsSpan(0, n), b, 1);
            Assert.True(a.AsSpan(0, n).SequenceEqual(b.AsSpan(0, n)));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(1.5)]
        [InlineData(2)]
        public void ShapingPreservesGlowPixelsAroundTheLiveTip(double dpi)
        {
            var motion = new TrailMotion();
            for (int i = 0; i <= 80; i++)
                motion.Push(new Point((int)(i * 6 * dpi), (int)((i % 8 < 4 ? 2 : -2) * dpi)),
                    i * .004, dpi, 1000, .18);
            var tip = new Point(motion.Latest.X + 5, motion.Latest.Y - 3);
            var path = new TrailVertex[TrailFairing.Segments + 1];
            var ink = new TrailInk(0x268aff, unchecked((int)0xff268aff), (float)(16 * dpi), Glow: true);
            var clip = new Rectangle(tip.X - 500, -100, 600, 200);
            TrailSurface Draw(bool shaping)
            {
                motion.Shaping = shaping;
                int n = motion.Sample(path, .32, dpi, 160, .18, out var alpha, tip);
                Assert.True(n > 16);
                var s = new TrailSurface { GlintMode = shaping ? 2 : 0 };
                s.Draw(path.AsSpan(0, n), ink, 0, 0, clip, alpha, energy: (float)motion.Energy);
                return s;
            }
            var original = Draw(false);
            var shaped = Draw(true);
            int r = (int)(8 * dpi);
            for (int y = tip.Y - r; y < tip.Y + r; y++)
            {
                ReadOnlySpan<byte> Row(TrailSurface s) => s.Pixels.AsSpan(
                    4 * ((y - s.Bounds.Top) * s.Bounds.Width + tip.X - r - s.Bounds.Left), 8 * r);
                Assert.True(Row(original).SequenceEqual(Row(shaped)));
            }
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(1)]
        public void StableGlintRejectsFineRippleButStillLightsTheOutside(int sign)
        {
            var path = new TrailVertex[49];
            for (int i = 0; i < path.Length; i++)
                path[i] = new(4 * i, sign * .25f * (i % 3 - 1), i / 48f);
            Assert.Equal(TrailGlow.Offset(path, 6, 16), TrailGlow.Offset(path, 6, 16, 2));
            Assert.NotEqual(Vector2.Zero, TrailGlow.Offset(path, 30, 16));
            Assert.Equal(Vector2.Zero, TrailGlow.Offset(path, 30, 16, 2));
            for (int i = 0; i < path.Length; i++)
                path[i] = path[i] with { Y = sign * .2f * (i - 30) * (i - 30) };
            Assert.Equal(Vector2.Zero, TrailGlow.Offset(path, 30, 16, 1));
            Assert.Equal(Vector2.Zero, TrailGlow.Offset(path, 0, 16, 2));
            Assert.Equal(Vector2.Zero, TrailGlow.Offset(path, 48, 16, 2));
            Assert.True(sign * TrailGlow.Offset(path, 30, 16, 2).Y < 0);
        }

        [Fact]
        public void StillPreviewSwitchesBothModesAndRestoresTheOriginalPixels()
        {
            var preview = new UI.TrailPlayback();
            var cursor = new TrailCursorInfo(true, false, 16, 0, 0, null, true);
            var options = new TrailOptions(true, 1000, 160, 180, false, unchecked((int)0xff268aff), Glow: true);
            var ink = TrailInk.Resolve(options, cursor, 1);
            byte[] Render(TrailOptions style)
            {
                preview.Render(.6, new Rectangle(0, 0, 240, 82), 1, style, cursor, ink);
                Assert.True(preview.HasRibbon);
                var surface = preview.Surface;
                Assert.Equal(style.Shaping ? 2 : 0, surface.GlintMode);
                return surface.Pixels.AsSpan(0, surface.Bounds.Width * surface.Bounds.Height * 4).ToArray();
            }
            var original = Render(options);
            Assert.False(original.AsSpan().SequenceEqual(Render(options with { Shaping = true })));
            Assert.True(original.AsSpan().SequenceEqual(Render(options)));
        }

        [Fact]
        public void WarmSamplingAndDrawingAllocateNothingWhenSwitchingGlint()
        {
            var motion = new TrailMotion { Shaping = true };
            for (int i = 0; i <= 80; i++)
                motion.Push(new Point(4 * i, i % 5), .002 * i, 1, 1000, .18);
            var surface = new TrailSurface { GlintMode = 2 };
            var ink = new TrailInk(0x268aff, unchecked((int)0xff268aff), 16, Glow: true);
            var clip = new Rectangle(0, -40, 360, 80);
            var path = new TrailVertex[TrailFairing.Segments + 1];
            void Frame()
            {
                int n = motion.Sample(path, .16, 1, 160, .18, out _);
                surface.Draw(path.AsSpan(0, n), ink, 0, 0, clip, energy: 1);
            }
            Frame();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 12; i++)
            {
                surface.GlintMode = i % 3;
                Frame();
            }
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Equal(0L, bytes);
        }
    }
}
