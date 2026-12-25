using System.Windows.Forms;

namespace ClickShow
{
    // The trail is suppressed only while the primary button is dragging a
    // gesture that began on an I-beam cursor. Crossing text later must not
    // interrupt an effect that started elsewhere.
    internal sealed class TextSelectionGesture
    {
        internal bool Active { get; private set; }

        internal void Press(MouseButtons button, bool isTextCursorAtPress, bool preview)
        {
            if (button == MouseButtons.Left)
                Active = !preview && isTextCursorAtPress;
        }

        internal void Release(MouseButtons button)
        {
            if (button == MouseButtons.Left) Active = false;
        }

        internal void Reset() => Active = false;
    }
}
