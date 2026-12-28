using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace ClickShow
{
    // Owned by the effects thread. Only Render creates a window, never an input edge.
    internal sealed class ActionBadge : IDisposable
    {
        private const double Lifetime = .56, Fade = .16;
        private const int MouseWidth = 56, Height = 58, KeySlot = 42;
        private static readonly (Keys Key, string Label)[] Caps =
        {
            (Keys.Control, "Ctrl"), (Keys.Shift, "Shift"), (Keys.Alt, "Alt"), (Keys.LWin, "Win")
        };

        private readonly record struct Mark(MouseButtons Held, MouseButtons Key, bool Twice,
            ScrollDirection? Wheel, Keys Modifiers, MouseButtons Dragging);

        private Mark _mark;
        private double _expires;
        private NativeLayeredWindow _window;
        private (Mark Mark, float Scale, int Argb, bool HighContrast, int MouseX, int Count) _art;
        private (Point Origin, byte Alpha)? _last;
        private bool _disposed;

        public bool Active => _mark.Held != 0 || _mark.Key != 0 || _mark.Wheel.HasValue;

        private static Keys Modifiers(Keys keys)
        {
            // LWin is a virtual-key code, not an independent bit in the modifiers mask.
            var flags = keys & (Keys.Control | Keys.Shift | Keys.Alt);
            return (keys & Keys.KeyCode) == Keys.LWin ? flags | Keys.LWin : flags;
        }

        public void Button(MouseButtons key, bool down, bool twice, Keys modifiers, double now)
        {
            if (_disposed || !double.IsFinite(now)
                || key is not (MouseButtons.Left or MouseButtons.Right or MouseButtons.Middle
                    or MouseButtons.XButton1 or MouseButtons.XButton2)
                || (!down && (_mark.Held & key) == 0)) return;

            var held = down ? _mark.Held | key : _mark.Held & ~key;
            var flags = Modifiers(modifiers);
            if (!down)
            {
                if (key == _mark.Key) twice |= _mark.Twice;
                // The renderer samples modifiers on down, not again at release.
                if (flags == Keys.None && _mark.Key != 0) flags = _mark.Modifiers;
            }
            _mark = new Mark(held, key, twice, null, flags, _mark.Dragging & held);
            _expires = down ? double.PositiveInfinity : now + Lifetime;
        }

        public void Drag(MouseButtons key)
        {
            if ((_mark.Held & key) != 0 && Enum.IsDefined(key))
                _mark = _mark with { Dragging = _mark.Dragging | key };
        }

        public void Wheel(ScrollDirection direction, Keys modifiers, double now)
        {
            if (_disposed || !double.IsFinite(now) || !Enum.IsDefined(direction)) return;
            _mark = _mark with
            {
                Key = MouseButtons.None, Twice = false, Wheel = direction, Modifiers = Modifiers(modifiers)
            };
            _expires = now + Lifetime;
        }

        public bool Render(Point point, double dpi, int argb, double now, Rectangle bounds, bool highContrast)
        {
            if (!Active) return false;
            if (!double.IsFinite(now) || (now >= _expires && _mark.Held == 0))
            {
                Clear();
                return false;
            }
            if (now >= _expires)
            {
                // A wheel pulse or another button's release must not end a held press.
                _mark = _mark with { Key = MouseButtons.None, Twice = false, Wheel = null };
                _expires = double.PositiveInfinity;
            }
            if (!bounds.Contains(point))
            {
                Hide();
                return true;
            }

            float scale = double.IsFinite(dpi) && dpi > 0 ? (float)Math.Clamp(dpi, .5, 8) : 1;
            int count = 0;
            foreach (var (key, _) in Caps)
                if ((_mark.Modifiers & key) == key) count++;
            int extra = (count + 1) / 2 * KeySlot;
            int width = (int)Math.Ceiling((MouseWidth + extra) * scale);
            int height = (int)Math.Ceiling(Height * scale);
            int x = Place(point.X, bounds.Left, bounds.Right, width, (int)Math.Round(22 * scale), out bool left);
            int y = Place(point.Y, bounds.Top, bounds.Bottom, height, (int)Math.Round(16 * scale), out _);
            byte alpha = _mark.Held != 0 ? (byte)255
                : (byte)Math.Round(255 * ScrollShape.Smooth(0, Fade, _expires - now));

            // Reuse the DIB for movement, repeated wheel ticks and the entire fade.
            var art = (_mark, scale, argb, highContrast, left ? extra : 0, count);
            var position = (new Point(x, y), alpha);
            _window ??= new NativeLayeredWindow();
            if (_art != art)
            {
                _art = art;
                _window.Render(width, height, Draw);
            }
            else if (_last == position && _window.Clip == bounds) return true;
            _window.Clip = bounds;
            _window.Present(x, y, alpha);
            _last = position;
            return true;
        }

        private static int Place(int tip, int min, int max, int size, int gap, out bool before)
        {
            before = max - tip < gap + size && tip - min > max - tip;
            // On a cropped preview keep the mouse nearest the pointer, not the keycaps.
            if (size > max - min) return before ? max - size : min;
            return Math.Clamp(before ? tip - gap - size : tip + gap, min, max - size);
        }

        private void Draw(Graphics g)
        {
            var (mark, scale, argb, highContrast, mouseX, count) = _art;
            g.CompositingMode = CompositingMode.SourceOver;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.ScaleTransform(scale, scale);
            var color = Color.FromArgb(argb);
            // Keep black contact marks readable even with a very dark selected accent.
            int Tint(byte channel) => 255 - (int)((255 - channel) * .54 * color.A / 255);
            using var lit = new SolidBrush(highContrast ? Color.White
                : Color.FromArgb(Tint(color.R), Tint(color.G), Tint(color.B)));
            using var body = new SolidBrush(highContrast ? Color.Black : Color.FromArgb(242, 24, 30, 41));
            using var halo = new Pen(highContrast ? Color.Black : Color.FromArgb(150, 7, 11, 19), 3.6f);
            using var rim = new Pen(Color.White, highContrast ? 1.9f : 1.35f)
                { StartCap = LineCap.Round, EndCap = LineCap.Round };
            using var ink = new Pen(Color.Black, 1.4f);
            using var font = new Font("Segoe UI", 11.5f, FontStyle.Bold, GraphicsUnit.Pixel);
            using var center = new StringFormat
            {
                Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap
            };

            void Cap(Rectangle rect, int radius, bool active, string label)
            {
                using var path = Rounded(rect, radius);
                g.DrawPath(halo, path);
                g.FillPath(active ? lit : body, path);
                g.DrawPath(rim, path);
                if (label != null) g.DrawString(label, font, active ? Brushes.Black : Brushes.White,
                    rect.X + rect.Width * .5f, rect.Y + rect.Height * .5f, center);
            }

            int index = 0;
            foreach (var (key, label) in Caps)
            {
                if ((mark.Modifiers & key) != key) continue;
                int x = (mouseX == 0 ? MouseWidth : 0) + index / 2 * KeySlot;
                int y = index % 2 != 0 ? 31 : index == count - 1 ? 19 : 7;
                Cap(new Rectangle(x + 2, y, 38, 20), 6, false, label);
                index++;
            }

            g.TranslateTransform(mouseX, 0);
            bool ActiveKey(MouseButtons key) => ((mark.Held | mark.Key) & key) != 0;
            using var shell = Rounded(new Rectangle(16, 3, 36, 52), 18);
            g.DrawPath(halo, shell);
            g.FillPath(body, shell);
            void Shoulder(MouseButtons key, int x)
            {
                if (!ActiveKey(key)) return;
                g.SetClip(new Rectangle(x, 2, 18, 24));
                g.FillPath(lit, shell);
                g.ResetClip();
            }
            Shoulder(MouseButtons.Left, 16);
            Shoulder(MouseButtons.Right, 34);
            g.DrawLine(ActiveKey(MouseButtons.Left) && ActiveKey(MouseButtons.Right) ? ink : rim, 34, 3, 34, 26);
            g.DrawLine(rim, 16, 26, 52, 26);
            g.DrawPath(rim, shell);
            Cap(new Rectangle(30, 9, 8, 14), 4, ActiveKey(MouseButtons.Middle), null);
            void Thumb(MouseButtons key, int y, string label)
            {
                int inset = (mark.Held & key) != 0 ? 2 : 0;
                Cap(new Rectangle(2 + inset, y, 12 - inset, 15), 4, ActiveKey(key), label);
            }
            Thumb(MouseButtons.XButton2, 16, "2");
            Thumb(MouseButtons.XButton1, 34, "1");

            void Contact(MouseButtons key, int x)
            {
                if ((mark.Held & key) != 0) g.FillEllipse(Brushes.Black, x - 2, 14, 4, 4);
                else if (mark.Key == key) g.DrawEllipse(ink, x - 2, 14, 4, 4);
            }
            Contact(MouseButtons.Left, 24);
            Contact(MouseButtons.Middle, 34);
            Contact(MouseButtons.Right, 44);
            rim.Width = 2.3f;
            if (mark.Held != 0) g.DrawLine(rim, 30, 49, 38, 49);
            if (mark.Twice)
            {
                using var number = new Font("Segoe UI", 15, FontStyle.Bold, GraphicsUnit.Pixel);
                g.DrawString("×2", number, Brushes.White, new RectangleF(18, 27, 32, 21), center);
            }
            else if (mark.Wheel is ScrollDirection direction)
            {
                g.TranslateTransform(34, 38);
                g.RotateTransform(direction switch
                {
                    ScrollDirection.Right => 90, ScrollDirection.Down => 180,
                    ScrollDirection.Left => -90, _ => 0
                });
                g.DrawLine(rim, 0, 6, 0, -6);
                g.DrawLine(rim, -5, -1, 0, -6);
                g.DrawLine(rim, 5, -1, 0, -6);
            }
            else if (mark.Dragging != 0)
            {
                g.TranslateTransform(34, 38);
                rim.Width = highContrast ? 2f : 1.65f;
                for (int i = 0; i < 4; i++)
                {
                    g.DrawLine(rim, 0, 0, 0, -7);
                    g.DrawLine(rim, -2.5f, -4.5f, 0, -7);
                    g.DrawLine(rim, 2.5f, -4.5f, 0, -7);
                    g.RotateTransform(90);
                }
            }
        }

        private static GraphicsPath Rounded(Rectangle rect, int radius)
        {
            int d = 2 * radius;
            var path = new GraphicsPath();
            path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void Hide()
        {
            if (_last.HasValue) _window.Hide();
            _last = null;
        }

        public void Clear()
        {
            _mark = default;
            _art = default;
            Hide();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _window?.Dispose();
            _disposed = true;
            _mark = default;
            _last = null;
        }
    }
}
