using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using ClickShow;
using Xunit;

namespace ClickShow.Tests
{
    [CollectionDefinition("Native handles", DisableParallelization = true)]
    public sealed class NativeHandleCollection { }

    [Collection("Native handles")]
    public sealed class NativeResourceTests
    {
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
