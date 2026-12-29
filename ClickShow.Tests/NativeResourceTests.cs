using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using ClickShow;
using ClickShow.Settings;
using Xunit;

namespace ClickShow.Tests
{
    [CollectionDefinition("Native handles", DisableParallelization = true)]
    public sealed class NativeHandleCollection { }

    [Collection("Native handles")]
    public sealed class NativeResourceTests
    {
        private static T Field<T>(object instance, string name) =>
            (T)instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!
                .GetValue(instance)!;

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);

        private static Rectangle Bounds(IntPtr hwnd)
        {
            Assert.True(GetWindowRect(hwnd, out var r));
            return Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
        }

        private sealed class DesktopFactAttribute : FactAttribute
        {
            public DesktopFactAttribute()
            {
                if (Environment.GetEnvironmentVariable("CLICKSHOW_TEST_DESKTOP") != "1")
                    Skip = "Set CLICKSHOW_TEST_DESKTOP=1 on an unlocked desktop to check composed pixels.";
            }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmFlush();

        [DllImport("user32.dll")]
        private static extern bool GetWindowDisplayAffinity(IntPtr hwnd, out uint affinity);

        [DesktopFact]
        public void CaptureSwitchUpdatesPooledAndNewLayersWithoutHidingThemOnScreen()
        {
            using var renderer = new EffectRenderer();
            var owner = Field<Utility.MessageThread>(renderer, "_owner");
            var setting = new AppSetting { PresentationProfile = VisualProfile.Capture(new AppearanceSetting(), true) };
            NativeLayeredWindow pooled = null;
            void Check(bool visible, bool presenting = false)
            {
                setting.ShowEffectsInCapture = visible;
                renderer.Configure(setting, paused: false, presenting: presenting);
                // Invoke runs at Send priority, so queue a barrier behind Configure first.
                using var applied = new ManualResetEventSlim();
                owner.Post(applied.Set);
                Assert.True(applied.Wait(3000));
                owner.Invoke(() =>
                {
                    var ring = Assert.Single(Field<List<NativeClickIndicator>>(renderer, "_rings"));
                    var window = Field<NativeLayeredWindow>(ring, "_window");
                    pooled ??= window;
                    Assert.Same(pooled, window);
                    using var later = new NativeLayeredWindow();
                    foreach (var layer in new[] { pooled, later })
                    {
                        var hwnd = Field<IntPtr>(layer, "_hwnd");
                        Assert.True(IsWindowVisible(hwnd));
                        Assert.True(GetWindowDisplayAffinity(hwnd, out var actual));
                        Assert.Equal(!visible && OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041) ? 0x11u : 0u, actual);
                    }
                });
            }
            Check(false);
            Check(false, presenting: true);
            Check(true, presenting: true);
            Check(false);
            Check(true);
        }

        [DesktopFact]
        public void DragPresentsDuringContinuousMotionWithoutWaitingForEachUpload()
        {
            RunSta(() =>
            {
                const int x = 40, y = 75, width = 224;
                using var strip = new NativeLayeredWindow();
                strip.Render(width, 80, g => g.Clear(Color.FromArgb(24, 28, 32)));
                strip.Present(x, y);
                using var sample = new Bitmap(width, 1);
                using var graphics = Graphics.FromImage(sample);
                using var finished = new ManualResetEventSlim();
                using var owner = new Utility.MessageThread("Continuous overlay test");
                var style = new EffectStyle(new Settings.AppearanceSetting
                {
                    IndicatorSize = 80, EnableHoldInertia = true, EnableHoldBreathing = true
                }, true);
                Exception failure = null;
                owner.Post(() =>
                {
                    try
                    {
                        using var ring = new NativeClickIndicator();
                        var point = new Point(x + 112, y + 40);
                        ring.Begin(point, 1, style, Color.DodgerBlue.ToArgb(), 0, true, null);
                        ring.SetWindowMoveMode(true);
                        var clock = Stopwatch.StartNew();
                        while (clock.ElapsedMilliseconds < 1200)
                        {
                            var time = clock.Elapsed.TotalSeconds;
                            point.X = x + 112 + (int)(75 * Math.Sin(5 * Math.PI * time));
                            ring.MoveHold(point, 1, 80, time + .3);
                            ring.Tick(time + .3);
                            Thread.Sleep(5);
                        }
                    }
                    catch (Exception ex) { failure = ex; }
                    finally { finished.Set(); }
                });

                // Only the independent reader samples the compositor. Never wait
                // for it on the rendering thread, even when the reader is slow.
                var clock = Stopwatch.StartNew();
                int crossings = 0, side = 0;
                while (!finished.IsSet && clock.ElapsedMilliseconds < 5000)
                {
                    graphics.CopyFromScreen(x, y + 40, 0, 0, sample.Size);
                    int first = width, last = -1;
                    for (int i = 0; i < width; i++)
                    {
                        var c = sample.GetPixel(i, 0);
                        if (c.B - c.R <= 55) continue;
                        first = Math.Min(first, i);
                        last = i;
                    }
                    if (last - first < 15) continue;
                    int center = (first + last) / 2;
                    int next = center < 75 ? -1 : center > 149 ? 1 : 0;
                    if (next == 0 || next == side) continue;
                    if (side != 0) crossings++;
                    side = next;
                }
                Assert.True(finished.IsSet, "Continuous renderer stalled.");
                Assert.Null(failure);
                Assert.True(crossings >= 3, $"Only {crossings} visible crossings during three round trips.");
            });
        }

        [DesktopFact]
        public void DragPublishesMovedPixelsToTheDesktopEvenWhenWindowBoundsStayFixed()
        {
            RunSta(() =>
            {
                // Reading the source DIB alone misses a successful upload that only
                // changes opacity. Sample just our opaque test strip after composition.
                const int x = 40, y = 75;
                using var strip = new NativeLayeredWindow();
                strip.Render(96, 32, g => g.Clear(Color.FromArgb(24, 28, 32)));
                strip.Present(x, y);
                using var marker = new NativeLayeredWindow();
                marker.Render(16, 16, g => g.Clear(Color.White));
                using var sample = new Bitmap(96, 1);
                using var graphics = Graphics.FromImage(sample);
                void Check(int lit, int cleared)
                {
                    for (var i = 0; i < 4; i++)
                    {
                        Assert.Equal(0, DwmFlush());
                        graphics.CopyFromScreen(x, y + 16, 0, 0, sample.Size);
                        if (sample.GetPixel(lit, 0).G > 150 && sample.GetPixel(cleared, 0).G < 100) return;
                    }
                    Assert.Fail($"Expected the marker at {lit}, not {cleared}. "
                        + $"Green values: {sample.GetPixel(lit, 0).G}, {sample.GetPixel(cleared, 0).G}.");
                }

                marker.Present(x + 8, y + 8, 255, dragging: true);
                Check(16, 80);
                marker.Present(x + 72, y + 8, 220, dragging: true);
                Check(80, 16);
                marker.Present(x + 8, y + 8, 220, dragging: true);
                Check(16, 80);
            });
        }

        [Fact]
        public void DragFollowsEveryFrameBetweenShapeRedrawsAndAcrossCanvasEdges()
        {
            RunSta(() =>
            {
                var style = new EffectStyle(new Settings.AppearanceSetting
                {
                    IndicatorSize = 135, EnableHoldInertia = true, EnableHoldBreathing = true
                }, true);
                using var ring = new NativeClickIndicator();
                var window = Field<NativeLayeredWindow>(ring, "_window");
                var hwnd = Field<IntPtr>(window, "_hwnd");
                var origin = new Point(-24000, -24000);
                ring.Begin(origin, 1, style, -1, 0, true, null);
                ring.SetWindowMoveMode(true);
                var oldBounds = Bounds(hwnd);
                int moved = 0, reused = 0;
                for (var i = 0; i < 75; i++)
                {
                    double now = .35 + i / 180d;
                    var p = new Point(origin.X + (int)(320 * Math.Sin(i * .12)),
                        origin.Y + (int)(155 * Math.Cos(i * .14)));
                    var lastDraw = Field<double>(ring, "_lastMoveRender");
                    ring.MoveHold(p, 1, 135, now);
                    ring.Tick(now);
                    var bounds = Bounds(hwnd);
                    var canvas = Field<object>(window, "_dragCanvas");
                    var rect = Field<Rectangle>(canvas, "_previous");
                    Assert.Equal(p.X, bounds.Left + rect.Left + rect.Width / 2);
                    Assert.Equal(p.Y, bounds.Top + rect.Top + rect.Height / 2);
                    if (bounds != oldBounds) moved++;
                    if (lastDraw == Field<double>(ring, "_lastMoveRender")) reused++;
                    oldBounds = bounds;
                }
                Assert.InRange(moved, 2, 20);
                Assert.InRange(reused, 30, 60);
                Assert.True(Field<float>(ring, "_stretch") > 0);
                ring.ReleaseAt(origin, 1, 135, .8);
                Assert.Null(Field<object>(window, "_dragCanvas"));
                Assert.True(ring.NeedsFrame);
            });
        }

        [Fact]
        public void DragMovesPixelsWithoutMovingWindowAndClearsOldPosition()
        {
            RunSta(() =>
            {
                using var window = new NativeLayeredWindow();
                var hwnd = Field<IntPtr>(window, "_hwnd");
                const int x = -26000, y = -26000;
                var pixels = new byte[13 * 15 * 4]; // non-aligned DIB stride
                Array.Fill(pixels, (byte)255);
                Assert.True(window.PresentPixels(pixels, 13, 15, x, y, dragging: true));
                var initial = Bounds(hwnd);
                Assert.True(initial.Contains(x, y));
                window.Present(x + 41, y - 30, 240, dragging: true);
                Assert.Equal(initial, Bounds(hwnd));
                var canvas = Field<object>(window, "_dragCanvas");
                var bits = Field<IntPtr>(canvas, "_pixels");
                int Pixel(int px, int py) => Marshal.ReadInt32(bits,
                    ((py - initial.Y) * initial.Width + px - initial.X) * 4);
                Assert.Equal(0, Pixel(x, y));
                Assert.Equal(-1, Pixel(x + 41, y - 30));
                Assert.Equal(-1, Pixel(x + 53, y - 16));
                Assert.Equal(0, Pixel(x + 54, y - 16));
                window.Present(x + 1200, y + 800, 255, dragging: true);
                Assert.True(Bounds(hwnd).Contains(x + 1200, y + 800));
                window.Hide();
                Assert.Null(Field<object>(window, "_dragCanvas"));
                Assert.True(IsWindowVisible(hwnd));
            });
        }

        [Theory]
        [InlineData(true, true)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(false, false)]
        public void DragRespectsInertiaDpiAndReleaseAndNeverUsesCanvasForPreview(bool glow, bool animate)
        {
            RunSta(() =>
            {
                var style = new EffectStyle(new Settings.AppearanceSetting
                {
                    IndicatorSize = 135, EnableHoldInertia = animate, EnableHoldBreathing = animate
                }, glow);
                using var ring = new NativeClickIndicator();
                var window = Field<NativeLayeredWindow>(ring, "_window");
                var hwnd = Field<IntPtr>(window, "_hwnd");
                var origin = new Point(-25000, -25000);
                ring.Begin(origin, 1, style, -1, 0, true, null);
                ring.SetWindowMoveMode(true);
                var next = new Point(origin.X + 75, origin.Y - 25);
                ring.MoveHold(next, 1, 135, .32);
                ring.Tick(.32);
                Assert.NotNull(Field<object>(window, "_dragCanvas"));
                Assert.Equal(glow && animate, Field<float>(ring, "_stretch") > 0);
                Assert.Equal(animate, ring.NeedsFrame);
                ring.MoveHold(next, 1.5, 135, .325);
                ring.Tick(.325);
                Assert.Equal(203, Field<int>(ring, "_size"));
                Assert.True(Bounds(hwnd).Contains(next));
                ring.ReleaseAt(origin, 1, 135, .33);
                Assert.Null(Field<object>(window, "_dragCanvas"));
                var bounds = Bounds(hwnd);
                Assert.Equal(origin.X, bounds.Left + bounds.Width / 2);
                Assert.Equal(origin.Y, bounds.Top + bounds.Height / 2);
                ring.Tick(1);
                Assert.True(ring.IsIdle);
                ring.Begin(origin, 1, style, -1, 2, true, new Rectangle(-25100, -25100, 200, 200));
                ring.SetWindowMoveMode(true);
                ring.MoveHold(next, 1, 135, 2.3);
                ring.Tick(2.3);
                Assert.Null(Field<object>(window, "_dragCanvas"));
            });
        }

        [Fact]
        public void FocusWindowPixelsMatchThePreviewWhenTheSurfaceGrowsAndShrinks()
        {
            RunSta(() =>
            {
                using var window = new NativeLayeredWindow();
                using var beacon = new FocusBeacon();
                var point = new Point(-25000, -25000);
                var screen = new Rectangle(-26000, -26000, 2000, 2000);
                beacon.Trigger(0, true);
                foreach (var (time, dpi) in new[] { (.4, 1.25), (.5, 2), (.8, 2), (.9, 1) })
                {
                    if (time == .5) Assert.True(beacon.DismissOnClick(point, time));
                    Assert.True(beacon.TryFrame(point, dpi, -1, time, false, screen, out var lens, out var shade));
                    foreach (var sprite in new[] { lens, shade })
                    {
                        var expected = new int[sprite.Size * sprite.Size];
                        sprite.Draw(MemoryMarshal.Cast<int, uint>(expected.AsSpan()));
                        Assert.True(window.PresentSprite(sprite));
                        Assert.Equal(sprite.Size, Field<int>(window, "_bufferWidth"));
                        Assert.Equal(sprite.Size, Field<int>(window, "_bufferHeight"));
                        var actual = new int[expected.Length];
                        Marshal.Copy(Field<IntPtr>(window, "_bits"), actual, 0, actual.Length);
                        Assert.True(expected.AsSpan().SequenceEqual(actual));
                    }
                }
            });
        }

        [Fact]
        public void FullScreenSpotlightMovesOneWindowBetweenDisplaysAndClearsItOnExit()
        {
            RunSta(() =>
            {
                using var beacon = new FocusBeacon();
                var a = new Rectangle(-26001, -25000, 1001, 719);
                var b = new Rectangle(a.Right, a.Top, 781, 923);
                NativeLayeredWindow Mask() => Field<NativeLayeredWindow>(beacon, "_screen");
                beacon.Trigger(0, true);
                Assert.True(beacon.Render(a.Location, 1, -1, .3, false, a, false));
                Assert.Null(Mask());
                Assert.True(beacon.Render(a.Location, 1, -1, .4, false, a, true));
                var hwnd = Field<IntPtr>(Mask(), "_hwnd");
                Assert.Equal(a, Bounds(hwnd));
                Assert.True(beacon.Render(new(a.Right - 1, a.Bottom - 1), 1, -1, .5, false, a, true));
                var bits = Field<IntPtr>(Mask(), "_bits");
                Assert.Equal(Color.Black.ToArgb(), Marshal.ReadInt32(bits));
                Assert.Equal(0, Marshal.ReadInt32(bits, (a.Width * a.Height - 1) * 4));
                Assert.True(beacon.Render(b.Location, 1.5, -1, .6, false, b, true));
                Assert.Equal(b, Bounds(hwnd));
                Assert.True(beacon.Render(b.Location, 1.5, -1, .7, false, b, false));
                Assert.Null(Mask());
                Assert.False(IsWindowVisible(hwnd));
                Assert.True(beacon.Render(b.Location, 1.5, -1, .8, false, b, true));
                hwnd = Field<IntPtr>(Mask(), "_hwnd");
                beacon.DismissOnClick(b.Location, .9);
                Assert.False(beacon.Render(b.Location, 1.5, -1, 1.5, false, b, true));
                Assert.False(IsWindowVisible(hwnd));
                Assert.Null(Mask());
            });
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void HeldRingUsesTheCurrentDisplayOnMoveAndReleaseButKeepsItsPreviewClip(bool glow)
        {
            RunSta(() =>
            {
                var style = new EffectStyle(new AppearanceSetting { IndicatorSize = 135 }, glow);
                var a = new Rectangle(-25400, -25000, 400, 400);
                var b = new Rectangle(-25000, -25000, 400, 400);
                var left = new Point(-25002, -24900);
                var right = new Point(-24998, -24900);
                using var ring = new NativeClickIndicator();
                var window = Field<NativeLayeredWindow>(ring, "_window");
                ring.Begin(left, 1, style, -1, 0, true, null, displayClip: a);
                ring.MoveHold(right, 1, 135, .4, b);
                ring.Tick(.4);
                Assert.False(ring.IsPreview);
                Assert.Equal(b, Field<Rectangle?>(ring, "_clip"));
                Assert.Equal(glow ? b : (Rectangle?)null, window.Clip);
                ring.ReleaseAt(left, 1, 135, .41, a);
                Assert.Equal(a, Field<Rectangle?>(ring, "_clip"));
                Assert.Equal(glow ? a : (Rectangle?)null, window.Clip);
                ring.Begin(left, 1, style, -1, 1, true, a);
                ring.MoveHold(right, 1, 135, 1.4, b);
                Assert.True(ring.IsPreview);
                Assert.Equal(a, Field<Rectangle?>(ring, "_clip"));
            });
        }

        private static void ButtonEdge(EffectRenderer renderer, MouseButtons key, Point point, bool down, double time) =>
            typeof(EffectRenderer).GetMethod(down ? "Press" : "Release", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(renderer, down ? new object[] { key, point, time, new IntPtr(42), false, Keys.None }
                                       : new object[] { key, point, time, new IntPtr(42) });

        [Theory]
        [InlineData(MouseButtons.Left, true, true)]
        [InlineData(MouseButtons.Right, false, true)]
        [InlineData(MouseButtons.Middle, true, false)]
        [InlineData(MouseButtons.XButton1, false, false)]
        [InlineData(MouseButtons.XButton2, true, true)]
        public void FocusDismissalReplacesOnlyOneTapAndDoesNotSeedAnEcho(MouseButtons key, bool glow, bool hold)
        {
            using var renderer = new EffectRenderer();
            Field<Utility.MessageThread>(renderer, "_owner").Invoke(() =>
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var beacon = new FocusBeacon();
                typeof(EffectRenderer).GetField("_beacon", flags).SetValue(renderer, beacon);
                var style = new EffectStyle(new AppearanceSetting { DoubleClickEcho = true, EnableHoldFeedback = hold }, glow);
                typeof(EffectRenderer).GetField("_style", flags).SetValue(renderer, style);
                var rings = Field<List<NativeClickIndicator>>(renderer, "_rings");
                var point = new Point(-26000, -26000);
                double step = Math.Min(.02, SystemInformation.DoubleClickTime / 8000d);
                void Edge(bool down, double time) => ButtonEdge(renderer, key, point, down, time);

                beacon.Trigger(0, followUntilIdle: true);
                Edge(true, 1);
                Assert.Empty(rings);
                Edge(false, 1 + step);
                Assert.Empty(rings);
                Assert.True(beacon.Active);
                Edge(true, 1 + 2 * step);
                Edge(false, 1 + 3 * step);
                var next = Assert.Single(rings);
                Assert.Null(Field<DoubleClickMotion>(next, "_motion"));
                Edge(true, 1 + 4 * step);
                Edge(false, 1 + 5 * step);
                Assert.NotNull(Field<DoubleClickMotion>(next, "_motion"));

                if (!hold) return;
                foreach (var ring in rings) ring.Tick(2);
                beacon.Trigger(2, followUntilIdle: true);
                Edge(true, 2.1);
                renderer.SetButtonDownProvider(_ => true);
                typeof(EffectRenderer).GetMethod("ProcessPresses", flags).Invoke(renderer,
                    new object[] { point, new IntPtr(42), 2.5, false });
                Assert.Single(rings, ring => !ring.IsIdle);
                Edge(false, 2.6);
            });
        }

        [Theory]
        [InlineData(DoubleClickStyle.Chase, true, true, false)]
        [InlineData(DoubleClickStyle.Chase, true, true, true)]
        [InlineData(DoubleClickStyle.Bloom, false, true, true)]
        [InlineData(DoubleClickStyle.Lens, true, false, true)]
        [InlineData(DoubleClickStyle.Lens, false, false, true)]
        public void DoubleClicksUseTheSelectedNativeRingsAndClearThemOnReuse(
            DoubleClickStyle choice, bool glow, bool hold, bool enabled)
        {
            using var renderer = new EffectRenderer();
            Field<Utility.MessageThread>(renderer, "_owner").Invoke(() =>
            {
                // Drive the real edge handlers in one dispatcher turn, far offscreen, with no hooks.
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var style = new EffectStyle(new AppearanceSetting
                {
                    DoubleClickEcho = enabled, DoubleClickStyle = choice, EnableHoldFeedback = hold
                }, glow);
                typeof(EffectRenderer).GetField("_style", flags).SetValue(renderer, style);
                var rings = Field<List<NativeClickIndicator>>(renderer, "_rings");
                var point = new Point(-26000, -26000);
                double step = Math.Min(.02, SystemInformation.DoubleClickTime / 8000d);
                void Edge(bool down, double time) => ButtonEdge(renderer, MouseButtons.Left, point, down, time);
                Edge(true, 0);
                Edge(false, step);
                Assert.False(Assert.Single(rings).IsIdle);
                Edge(true, 2 * step);
                Edge(false, 3 * step);
                Assert.Equal(2, rings.Count);
                var motion = Field<DoubleClickMotion>(rings[1], "_motion");
                if (enabled) Assert.Equal(choice, motion.Style);
                else Assert.Null(motion);
                Assert.Same(motion, Field<DoubleClickMotion>(rings[0], "_motion"));
                foreach (var ring in rings) ring.Tick(3 * step + .07);
                if (enabled && !glow && choice == DoubleClickStyle.Lens)
                {
                    var lens = Field<RectangleF>(rings[1], "_ellipse");
                    Assert.True(lens.Width > lens.Height);
                }
                foreach (var ring in rings)
                {
                    ring.Tick(1);
                    Assert.True(ring.IsIdle);
                }
                Edge(true, 2);
                Edge(false, 2 + step);
                Assert.Null(Field<DoubleClickMotion>(rings[0], "_motion"));
                Assert.Equal(2d, rings[0].TapStart);
                if (hold)
                {
                    Edge(true, 2 + 2 * step);
                    renderer.SetButtonDownProvider(_ => true);
                    typeof(EffectRenderer).GetMethod("ProcessPresses", flags).Invoke(renderer,
                        new object[] { point, new IntPtr(42), 2.4, false });
                    Edge(false, 2.5);
                    Assert.Null(Field<DoubleClickMotion>(rings[1], "_motion"));
                    Assert.True(rings[1].NeedsFrame);
                }
                foreach (var ring in rings) ring.Tick(3);
            });
        }

        [Fact]
        public void AnimatedReleaseReturnsNativeHandlesToBaselineOnOwner()
        {
            using var owner = new Utility.MessageThread("ClickShow handle test");
            owner.Invoke(() =>
            {
                var style = new EffectStyle(new Settings.AppearanceSetting
                {
                    IndicatorSize = 50, RippleDurationMs = 400, RippleEasing = "ElasticOut"
                }, true);
                var position = new System.Drawing.Point(-30000, -30000);
                var user = GetGuiResources(GetCurrentProcess(), 1);
                var gdi = GetGuiResources(GetCurrentProcess(), 0);
                for (int i = 0; i < 100; i++)
                {
                    using var ring = new NativeClickIndicator();
                    ring.Begin(position, 1, style, -123456, 1, false, null, pressed: true);
                    ring.Promote(1.3);
                    ring.Tick(2.2);
                    ring.MoveHold(new System.Drawing.Point(-29990, -29990), 1.5, 50, 2.3);
                    ring.Release(2.4);
                    ring.Tick(2.71);
                    Assert.False(ring.IsIdle);
                    ring.Tick(2.81);
                    Assert.True(ring.IsIdle);
                }
                Assert.InRange(GetGuiResources(GetCurrentProcess(), 1), 0u, user + 3);
                Assert.InRange(GetGuiResources(GetCurrentProcess(), 0), 0u, gdi + 3);
            });
        }

        [Fact]
        public void LayeredWindow_CreateRenderDispose_DoesNotLeakGuiHandles()
        {
            RunSta(() =>
            {
                var userBefore = GetGuiResources(GetCurrentProcess(), 1);
                var gdiBefore = GetGuiResources(GetCurrentProcess(), 0);

                for (var i = 0; i < 50; i++)
                {
                    using var window = new NativeLayeredWindow();
                    window.Render(64, 64, graphics =>
                    {
                        using var brush = new System.Drawing.SolidBrush(
                            System.Drawing.Color.FromArgb(160, 30, 144, 255));
                        graphics.FillEllipse(brush, 2, 2, 60, 60);
                    });
                }

                var userAfter = GetGuiResources(GetCurrentProcess(), 1);
                var gdiAfter = GetGuiResources(GetCurrentProcess(), 0);
                Assert.InRange(userAfter, 0u, userBefore + 8u);
                Assert.InRange(gdiAfter, 0u, gdiBefore + 8u);
            });
        }

        [Fact]
        public void LayeredWindow_RemainsVisibleAndTransparentWhenHidden()
        {
            RunSta(() =>
            {
                using var window = new NativeLayeredWindow();
                var hwnd = (IntPtr)typeof(NativeLayeredWindow)
                    .GetField("_hwnd", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .GetValue(window)!;
                Assert.True(IsWindowVisible(hwnd));

                window.Hide();

                // Keeping the surface shown avoids DWM direct-flip transitions on every
                // effect; idle content is made fully transparent instead of hiding the HWND.
                Assert.True(IsWindowVisible(hwnd));
            });
        }

        [Fact]
        public void WindowAtPoint_SkipsPersistentOverlaySurfaces()
        {
            RunSta(() =>
            {
                using var window = new NativeLayeredWindow();
                var hwnd = (IntPtr)typeof(NativeLayeredWindow)
                    .GetField("_hwnd", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .GetValue(window)!;
                Assert.True(WindowHelper.IsOwnOverlayWindow(hwnd));
                Assert.False(WindowHelper.IsOwnOverlayWindow(WindowHelper.WindowAtPoint(0, 0)));
            });
        }

        private static void RunSta(Action action)
        {
            Exception error = null;
            var thread = new Thread(() =>
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    error = ex;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (error != null)
            {
                throw new AggregateException(error);
            }
        }

        [DllImport("user32.dll")]
        private static extern uint GetGuiResources(IntPtr process, uint flags);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hwnd);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();
    }
}
