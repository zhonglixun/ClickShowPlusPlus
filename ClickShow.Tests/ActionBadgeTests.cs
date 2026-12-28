using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    [Collection("Native handles")]
    public sealed class ActionBadgeTests
    {
        private static readonly Rectangle Area = new(-24000, -24000, 480, 240);

        private static T Field<T>(object target, string name) =>
            (T)target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(target);

        private static Rectangle Presented(NativeLayeredWindow window) =>
            new(Field<int>(window, "_lastX"), Field<int>(window, "_lastY"),
                Field<int>(window, "_lastWidth"), Field<int>(window, "_lastHeight"));

        [Fact]
        public void HeldButtonsKeepSchedulingWithoutRipplesUntilTheLastRelease()
        {
            using var badge = new ActionBadge();
            bool Tick(double now) => badge.Render(Point.Empty, 1, -1, now, Rectangle.Empty, false);
            badge.Button(MouseButtons.Left, false, false, Keys.None, 0);
            Assert.False(badge.Active);
            badge.Button(MouseButtons.Left, true, false, Keys.Control, 0);
            badge.Button(MouseButtons.XButton2, true, false, Keys.None, .1);
            badge.Wheel(ScrollDirection.Down, Keys.Shift, .2);
            Assert.True(Tick(3));
            badge.Button(MouseButtons.Left, false, false, Keys.None, 3);
            Assert.True(Tick(10));
            badge.Button(MouseButtons.XButton2, false, false, Keys.None, 10);
            Assert.True(Tick(10.1));
            Assert.False(Tick(11));
            Assert.False(badge.Active);
            Assert.Null(Field<NativeLayeredWindow>(badge, "_window"));
        }

        [Fact]
        public void WheelRenewsItsLifetimeAndClearOrDisposeStopsItImmediately()
        {
            using var badge = new ActionBadge();
            badge.Wheel(ScrollDirection.Up, Keys.None, 0);
            badge.Wheel(ScrollDirection.Left, Keys.Alt, .4);
            Assert.True(badge.Render(Point.Empty, 1, -1, .7, Rectangle.Empty, false));
            Assert.False(badge.Render(Point.Empty, 1, -1, 1.5, Rectangle.Empty, false));
            badge.Button(MouseButtons.Middle, true, true, Keys.LWin, 2);
            badge.Clear();
            Assert.False(badge.Active);
            badge.Wheel(ScrollDirection.Right, Keys.None, 3);
            Assert.True(badge.Active);
            badge.Dispose();
            badge.Button(MouseButtons.Right, true, false, Keys.Shift, 4);
            Assert.False(badge.Active);
        }

        [Fact]
        public void OnlyModifierCapsAffectSizeAndTheClippedSurfaceFlipsAtNegativeMonitorEdges()
        {
            using var owner = new MessageThread("Badge layout");
            owner.Invoke(() =>
            {
                using var badge = new ActionBadge();
                var tip = Area.Location + new Size(1, 1);
                const Keys pair = Keys.Control | Keys.Shift;
                badge.Wheel(ScrollDirection.Up, pair, 0);
                Assert.True(badge.Render(tip, 1, -1, 0, Area, false));
                var window = Field<NativeLayeredWindow>(badge, "_window");
                var first = Presented(window);
                Assert.True(first.Left > tip.X && first.Top > tip.Y);
                badge.Wheel(ScrollDirection.Down, pair | Keys.A, .01);
                Assert.True(badge.Render(tip, 1, -1, .01, Area, false));
                Assert.Equal(first, Presented(window));
                badge.Wheel(ScrollDirection.Left, pair | Keys.LWin, .02);
                Assert.True(badge.Render(tip, 1, -1, .02, Area, false));
                var full = Presented(window);
                Assert.True(full.Width > first.Width);
                tip = new Point(Area.Right - 1, Area.Bottom - 1);
                badge.Wheel(ScrollDirection.Right, pair | Keys.LWin | Keys.Alt, .03);
                Assert.True(badge.Render(tip, 2, -1, .03, Area, true));
                var flipped = Presented(window);
                Assert.Equal(full.Width * 2, flipped.Width);
                Assert.Equal(full.Height * 2, flipped.Height);
                Assert.True(flipped.Right < tip.X && flipped.Bottom < tip.Y && Area.Contains(flipped));

                var crop = new Rectangle(tip.X - 15, tip.Y - 20, 16, 21);
                Assert.True(badge.Render(tip, 2, -1, .04, crop, true));
                Assert.Equal(crop, Presented(window));
            });
        }

        [Fact]
        public void DragLatchesPerHeldButtonAndYieldsToWheelAndDoubleClick()
        {
            using var owner = new MessageThread("Badge drag");
            owner.Invoke(() =>
            {
                using var badge = new ActionBadge();
                Bitmap Draw(double now)
                {
                    Assert.True(badge.Render(Area.Location, 1, -1, now, Area, true));
                    return Field<Bitmap>(Field<NativeLayeredWindow>(badge, "_window"), "_bitmap");
                }
                static bool FourTips(Bitmap image) =>
                    image.GetPixel(27, 38).R > 128 && image.GetPixel(41, 38).R > 128
                    && image.GetPixel(34, 31).R > 128 && image.GetPixel(34, 45).R > 128;

                badge.Button(MouseButtons.Left, true, false, Keys.None, 0);
                badge.Drag(MouseButtons.Right);
                Assert.False(PalmHasInk(Draw(.1)));
                badge.Drag(MouseButtons.Left);
                Assert.True(FourTips(Draw(.2)));
                badge.Wheel(ScrollDirection.Up, Keys.None, .3);
                var wheel = Draw(.4);
                Assert.True(PalmHasInk(wheel));
                Assert.False(FourTips(wheel));
                Assert.True(FourTips(Draw(1)));

                badge.Button(MouseButtons.Right, true, true, Keys.None, 2);
                var twice = Draw(2);
                Assert.True(PalmHasInk(twice));
                Assert.False(FourTips(twice));
                badge.Button(MouseButtons.Right, false, false, Keys.None, 2.1);
                Assert.True(FourTips(Draw(3)));
                badge.Button(MouseButtons.Middle, true, false, Keys.None, 4);
                badge.Button(MouseButtons.Left, false, false, Keys.None, 4.1);
                Assert.False(PalmHasInk(Draw(4.2)));
            });
        }

        [Fact]
        public void HighContrastDoubleMarkSurvivesAQuickReleaseAndTheNextSingleClearsIt()
        {
            using var owner = new MessageThread("Badge artwork");
            owner.Invoke(() =>
            {
                using var badge = new ActionBadge();
                bool Draw(double now) => badge.Render(Area.Location, 1, Color.Red.ToArgb(), now, Area, true);
                badge.Button(MouseButtons.Left, true, true, Keys.Control, 0);
                badge.Button(MouseButtons.Left, false, false, Keys.None, .01);
                Assert.True(Draw(.02));
                var window = Field<NativeLayeredWindow>(badge, "_window");
                var image = Field<Bitmap>(window, "_bitmap");
                Assert.Equal(0, image.GetPixel(0, 0).A);
                Assert.Equal(Color.White.ToArgb(), image.GetPixel(22, 21).ToArgb());
                Assert.Equal(Color.Black.ToArgb(), image.GetPixel(45, 21).ToArgb());
                Assert.True(PalmHasInk(image));
                badge.Button(MouseButtons.Right, true, false, Keys.None, .1);
                Assert.True(Draw(.1));
                Assert.False(PalmHasInk(Field<Bitmap>(window, "_bitmap")));
            });
        }

        private static bool PalmHasInk(Bitmap image)
        {
            for (int y = 30; y < 45; y++)
                for (int x = 23; x < 46; x++)
                    if (image.GetPixel(x, y).R > 128) return true;
            return false;
        }
    }
}
