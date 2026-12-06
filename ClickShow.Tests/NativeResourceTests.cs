using System;
using System.Runtime.InteropServices;
using System.Threading;
using ClickShow;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class NativeResourceTests
    {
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

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();
    }
}
