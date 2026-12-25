using System.Drawing;
using System.Windows.Forms;
using ClickShow.Settings;
using Xunit;
using Press = ClickShow.Entities.MouseButtonState;

namespace ClickShow.Tests
{
    public sealed class TextSelectionGestureTests
    {
        [Fact]
        public void HoldTextSelectionIsSnapshottedAtPress()
        {
            var style = new EffectStyle(new AppearanceSetting());
            var textStart = new Press
            {
                Dpi = 1, Style = style, TextSelection = true
            };
            Assert.False(textStart.WantsHold(new Point(100, 0), 2));

            var normalStart = new Press
            {
                Dpi = 1, Style = style, TextSelection = false
            };
            Assert.True(normalStart.WantsHold(new Point(16, 0), .1));
        }

        [Theory]
        [InlineData(false, true, true, true)]
        [InlineData(true, true, true, false)]
        [InlineData(false, false, true, false)]
        [InlineData(false, true, false, false)]
        public void OnlyTextPressOutsidePreviewSuppressesHold(
            bool preview, bool suppressText, bool textAtPress, bool expected)
        {
            Assert.Equal(expected, EffectRenderer.SuppressesHoldAtPress(
                preview, suppressText, textAtPress));
        }

        [Fact]
        public void TrailSelectionStartsOnPrimaryTextPressAndEndsOnPrimaryRelease()
        {
            var gesture = new TextSelectionGesture();
            gesture.Press(MouseButtons.Left, isTextCursorAtPress: true, preview: false);
            Assert.True(gesture.Active);

            gesture.Press(MouseButtons.Right, isTextCursorAtPress: false, preview: false);
            Assert.True(gesture.Active);
            gesture.Release(MouseButtons.Right);
            Assert.True(gesture.Active);

            gesture.Release(MouseButtons.Left);
            Assert.False(gesture.Active);
            gesture.Press(MouseButtons.Left, isTextCursorAtPress: false, preview: false);
            Assert.False(gesture.Active);
        }

        [Fact]
        public void PreviewAndResetNeverCaptureDesktopTextSelection()
        {
            var gesture = new TextSelectionGesture();
            gesture.Press(MouseButtons.Left, isTextCursorAtPress: true, preview: true);
            Assert.False(gesture.Active);

            gesture.Press(MouseButtons.Left, isTextCursorAtPress: true, preview: false);
            gesture.Reset();
            Assert.False(gesture.Active);
        }
    }
}
