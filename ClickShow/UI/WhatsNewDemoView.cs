using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using ClickShow.Utility;

namespace ClickShow.UI
{
    // Built-in, self-contained motion samples for visual-only update highlights.
    // They use the same system fonts and theme brushes as the rest of the app.
    public sealed class WhatsNewDemoView : FrameworkElement
    {
        public static readonly DependencyProperty KindProperty =
            DependencyProperty.Register(
                nameof(Kind),
                typeof(UpdateDemoKind),
                typeof(WhatsNewDemoView),
                new FrameworkPropertyMetadata(UpdateDemoKind.None,
                    FrameworkPropertyMetadataOptions.AffectsRender, OnStateChanged));

        public static readonly DependencyProperty ActiveProperty =
            DependencyProperty.Register(
                nameof(Active),
                typeof(bool),
                typeof(WhatsNewDemoView),
                new FrameworkPropertyMetadata(false,
                    FrameworkPropertyMetadataOptions.AffectsRender, OnStateChanged));

        private bool _hooked;
        private readonly DispatcherTimer _timer = new(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };
        private long _started;

        public WhatsNewDemoView()
        {
            Loaded += (_, _) => UpdateHook();
            Unloaded += (_, _) => UpdateHook();
            IsVisibleChanged += (_, _) => UpdateHook();
            _timer.Tick += (_, _) => InvalidateVisual();
        }

        public UpdateDemoKind Kind
        {
            get => (UpdateDemoKind)GetValue(KindProperty);
            set => SetValue(KindProperty, value);
        }

        public bool Active
        {
            get => (bool)GetValue(ActiveProperty);
            set => SetValue(ActiveProperty, value);
        }

        protected override Size MeasureOverride(Size availableSize) =>
            new Size(double.IsInfinity(availableSize.Width) ? 420 : availableSize.Width, 132);

        private static void OnStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var view = (WhatsNewDemoView)d;
            view._started = Stopwatch.GetTimestamp();
            view.UpdateHook();
            view.InvalidateVisual();
        }

        private void UpdateHook()
        {
            var shouldHook = Active && Kind != UpdateDemoKind.None && IsLoaded && IsVisible
                && SystemParameters.ClientAreaAnimation;
            if (shouldHook == _hooked)
            {
                return;
            }
            if (shouldHook)
            {
                _started = Stopwatch.GetTimestamp();
                _timer.Start();
            }
            else
            {
                _timer.Stop();
            }
            _hooked = shouldHook;
        }

        private double Seconds =>
            _hooked ? (Stopwatch.GetTimestamp() - _started) / (double)Stopwatch.Frequency : .42;

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            var width = ActualWidth;
            var height = ActualHeight;
            if (width < 24 || height < 24)
            {
                return;
            }

            var rect = new Rect(0, 0, width, height);
            var surface = TryFindResource("SurfaceSubtle") as Brush
                ?? new SolidColorBrush(Color.FromArgb(18, 128, 128, 128));
            var border = TryFindResource("CardBorder") as Brush
                ?? new SolidColorBrush(Color.FromArgb(32, 128, 128, 128));
            dc.DrawRoundedRectangle(surface, new Pen(border, 1), rect, 8, 8);
            dc.PushClip(new RectangleGeometry(rect, 8, 8));
            try
            {
                var time = Seconds;
                switch (Kind)
                {
                    case UpdateDemoKind.Ripple:
                        DrawRipple(dc, width, height, time);
                        break;
                    case UpdateDemoKind.Hold:
                        DrawHold(dc, width, height, time);
                        break;
                    case UpdateDemoKind.Scroll:
                        DrawScroll(dc, width, height, time);
                        break;
                    case UpdateDemoKind.Hover:
                        DrawHover(dc, width, height, time);
                        break;
                    case UpdateDemoKind.Trail:
                        DrawTrail(dc, width, height, time);
                        break;
                }
            }
            finally
            {
                dc.Pop();
            }
        }

        private void DrawRipple(DrawingContext dc, double width, double height, double seconds)
        {
            const double cycle = 1.2;
            var local = seconds % cycle - .1;
            var accent = ResourceColor("Accent", Color.FromRgb(59, 130, 246));
            var pointer = ResourceColor("TextPrimary", Colors.Black);
            var center = new Point(width * .34, height * .55);
            if (local >= 0)
            {
                var p = Math.Clamp(local / .68, 0, 1);
                var eased = CubicOut(p);
                var maxRadius = Math.Min(height * .42, width * .18);
                var radius = 18 + (maxRadius - 18) * eased;
                var alpha = p < .12 ? p / .12 : 1 - SmoothStep(.60, 1, p);
                DrawGlowRing(dc, accent, center, radius, 3.4, alpha * .98);
            }
            DrawArrow(dc, center, .82, pointer);
        }

        private void DrawHold(DrawingContext dc, double width, double height, double seconds)
        {
            const double cycle = 2.25;
            var t = seconds % cycle;
            var accent = ResourceColor("Accent", Color.FromRgb(59, 130, 246));
            var pointer = ResourceColor("TextPrimary", Colors.Black);
            var center = new Point(width * .5, height * .52);
            var maxRadius = Math.Min(height * .42, width * .17);
            var holdRadius = maxRadius * .55;
            double radius, alpha;
            if (t < .28)
            {
                radius = holdRadius * .48 + (holdRadius - holdRadius * .48) * CubicOut(t / .28);
                alpha = 1;
            }
            else if (t < 1.22)
            {
                radius = holdRadius * (1 + .026 * Math.Sin((t - .28) * Math.PI * 2 / .72));
                alpha = 1;
            }
            else if (t < 1.88)
            {
                var p = (t - 1.22) / .66;
                radius = holdRadius + (maxRadius - holdRadius) * CubicOut(p);
                alpha = 1 - p;
            }
            else
            {
                radius = 0;
                alpha = 0;
            }
            if (alpha > 0)
            {
                DrawGlowRing(dc, accent, center, radius, 3.8, alpha);
            }
            DrawArrow(dc, center, .82, pointer);
        }

        private void DrawScroll(DrawingContext dc, double width, double height, double seconds)
        {
            const double pulse = .7;
            var t = seconds % (pulse * 2);
            var index = (int)(t / pulse);
            var p = (t % pulse) / pulse;
            var accent = ResourceColor("Accent", Color.FromRgb(59, 130, 246));
            var pointer = ResourceColor("TextPrimary", Colors.Black);
            var center = new Point(width * .5, height * .53);
            var direction = index == 0 ? -1 : 1;
            var alpha = Math.Sin(Math.PI * p) * (index == 0 ? 1 : .82);
            var eased = CubicOut(p);
            var start = new Point(center.X, center.Y + direction * 22);
            var end = new Point(center.X, center.Y + direction * (34 + 22 * eased));
            var halo = new Pen(WithAlpha(accent, alpha * .10), 11)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            var core = new Pen(WithAlpha(accent, alpha * .95), 4)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            dc.DrawLine(halo, start, end);
            dc.DrawLine(core, start, end);
            var tipX = end.X;
            var tipY = end.Y + direction * 7;
            var chevron = new Pen(core.Brush, 2.2)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            dc.DrawLine(chevron, new Point(tipX - 5, tipY - direction * 5), new Point(tipX, tipY));
            dc.DrawLine(chevron, new Point(tipX + 5, tipY - direction * 5), new Point(tipX, tipY));
            DrawArrow(dc, center, .82, pointer);
        }

        private void DrawHover(DrawingContext dc, double width, double height, double seconds)
        {
            const double cycle = 2.4;
            var p = (seconds % cycle) / cycle;
            var angle = p * Math.PI * 2;
            var accent = ResourceColor("Accent", Color.FromRgb(59, 130, 246));
            var pointer = ResourceColor("TextPrimary", Colors.Black);
            var center = new Point(
                width * .5 + Math.Sin(angle) * width * .15,
                height * .5 + Math.Sin(angle * 2) * height * .12);
            dc.DrawEllipse(WithAlpha(accent, .10), null, center, 23, 23);
            dc.DrawEllipse(WithAlpha(accent, .18), null, center, 15, 15);
            dc.DrawEllipse(WithAlpha(accent, .95), null, center, 7.5, 7.5);
            dc.DrawEllipse(WithAlpha(Colors.White, .34), null, center, 3, 3);
            DrawArrow(dc, center, .78, pointer);
        }

        private void DrawTrail(DrawingContext dc, double width, double height, double seconds)
        {
            const double cycle = 2.3;
            const double travelTime = 1.42;
            var t = seconds % cycle;
            var p = t < travelTime ? EaseInOutCubic(t / travelTime) : 1;
            var fade = t < travelTime ? 1 : Math.Clamp(1 - (t - travelTime) / .56, 0, 1);
            if (fade <= 0)
            {
                return;
            }

            var accent = ResourceColor("Accent", Color.FromRgb(59, 130, 246));
            var pointer = ResourceColor("TextPrimary", Colors.Black);
            var p0 = new Point(width * .16, height * .64);
            var p1 = new Point(width * .34, height * .12);
            var p2 = new Point(width * .60, height * .92);
            var p3 = new Point(width * .85, height * .34);
            var tailSpan = .27 * (.3 + .7 * fade);
            const int segments = 28;
            for (var i = 0; i < segments; i++)
            {
                var f0 = Math.Max(0, p - tailSpan * (1 - i / (double)segments));
                var f1 = Math.Max(0, p - tailSpan * (1 - (i + 1) / (double)segments));
                if (f1 <= 0 || f1 <= f0)
                {
                    continue;
                }
                var a = PointOnCubic(p0, p1, p2, p3, f0);
                var b = PointOnCubic(p0, p1, p2, p3, f1);
                var u = (i + 1) / (double)segments;
                var w = .9 + 6.2 * Math.Pow(u, 1.35);
                var halo = new Pen(WithAlpha(accent, .07 * fade * u), w * 3.1)
                {
                    StartLineCap = PenLineCap.Round,
                    EndLineCap = PenLineCap.Round
                };
                var core = new Pen(WithAlpha(accent, (.05 + .88 * Math.Pow(u, 1.15)) * fade), w)
                {
                    StartLineCap = PenLineCap.Round,
                    EndLineCap = PenLineCap.Round
                };
                dc.DrawLine(halo, a, b);
                dc.DrawLine(core, a, b);
            }
            var tip = PointOnCubic(p0, p1, p2, p3, p);
            DrawArrow(dc, tip, .82, pointer);
        }

        private void DrawGlowRing(DrawingContext dc, Color color, Point center, double radius,
            double strokeWidth, double alpha)
        {
            if (alpha <= 0 || radius <= 0)
            {
                return;
            }
            for (var i = 0; i < 3; i++)
            {
                var extra = 3 + i * 3.5;
                var halo = new Pen(WithAlpha(color, alpha * (.10 - i * .022)), strokeWidth + extra * 2);
                dc.DrawEllipse(null, halo, center, radius, radius);
            }
            dc.DrawEllipse(null, new Pen(WithAlpha(color, Math.Min(1, alpha)), strokeWidth),
                center, radius, radius);
            dc.DrawEllipse(null,
                new Pen(WithAlpha(Colors.White, alpha * .25), Math.Max(.8, strokeWidth * .34)),
                center, radius, radius);
        }

        private static void DrawArrow(DrawingContext dc, Point tip, double scale, Color color)
        {
            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                ctx.BeginFigure(tip, true, true);
                ctx.LineTo(new Point(tip.X, tip.Y + 18 * scale), true, true);
                ctx.LineTo(new Point(tip.X + 4.6 * scale, tip.Y + 13.8 * scale), true, true);
                ctx.LineTo(new Point(tip.X + 8 * scale, tip.Y + 21 * scale), true, true);
                ctx.LineTo(new Point(tip.X + 11 * scale, tip.Y + 19.6 * scale), true, true);
                ctx.LineTo(new Point(tip.X + 7.8 * scale, tip.Y + 12.6 * scale), true, true);
                ctx.LineTo(new Point(tip.X + 14 * scale, tip.Y + 12.6 * scale), true, true);
            }
            geometry.Freeze();
            dc.DrawGeometry(new SolidColorBrush(color), null, geometry);
        }

        private Color ResourceColor(string key, Color fallback) =>
            TryFindResource(key) is SolidColorBrush brush ? brush.Color : fallback;

        private static SolidColorBrush WithAlpha(Color color, double alpha)
        {
            var brush = new SolidColorBrush(Color.FromArgb(
                (byte)Math.Clamp((int)Math.Round(alpha * 255), 0, 255),
                color.R, color.G, color.B));
            brush.Freeze();
            return brush;
        }

        private static Point PointOnCubic(Point p0, Point p1, Point p2, Point p3, double t)
        {
            var u = 1 - t;
            var a = u * u * u;
            var b = 3 * u * u * t;
            var c = 3 * u * t * t;
            var d = t * t * t;
            return new Point(
                a * p0.X + b * p1.X + c * p2.X + d * p3.X,
                a * p0.Y + b * p1.Y + c * p2.Y + d * p3.Y);
        }

        private static double CubicOut(double value)
        {
            var u = 1 - Math.Clamp(value, 0, 1);
            return 1 - u * u * u;
        }

        private static double EaseInOutCubic(double value)
        {
            var v = Math.Clamp(value, 0, 1);
            return v < .5 ? 4 * v * v * v : 1 - Math.Pow(-2 * v + 2, 3) / 2;
        }

        private static double SmoothStep(double edge0, double edge1, double value)
        {
            var p = Math.Clamp((value - edge0) / (edge1 - edge0), 0, 1);
            return p * p * (3 - 2 * p);
        }
    }
}
