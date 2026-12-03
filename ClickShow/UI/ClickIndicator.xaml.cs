using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using ClickShow.Utility;

namespace ClickShow
{
    /// <summary>
    /// 波纹特效窗口。动画驱动缩放与透明度（渲染线程），不触发布局重算。
    /// </summary>
    public partial class ClickIndicator : Window
    {
        // 高刷屏上限；实际帧率由显示器刷新率封顶
        private const int MaxFrameRate = 120;
        private const double StartScale = 0.2;
        private const double HoldStartScale = 0.55;
        // 抬起波纹比按下略短，保持原版比例
        private const double UpDurationRatio = 0.75;

        public int LastLiveTime { get; set; } = Environment.TickCount;
        private int _frameRate = MaxFrameRate;
        private bool _isHolding;
        private bool _holdBreathing = true;

        public ClickIndicator(double size)
        {
            ShowActivated = false;
            InitializeComponent();

            this.Width = size;
            this.Height = size;

            SourceInitialized += OnSourceInitialized;
        }

        public bool IsIdle { get; private set; } = false;

        public void Prepare()
        {
            IsIdle = false;
        }

        public void Play(Brush circleBrush, bool isDown, double durationSeconds, IEasingFunction easing, int frameRate)
        {
            this.LastLiveTime = Environment.TickCount;
            IsIdle = false;
            _isHolding = false;
            _frameRate = NormalizeFrameRate(frameRate);

            TheCircle.BeginAnimation(OpacityProperty, null);
            TheCircle.BeginAnimation(Shape.StrokeThicknessProperty, null);
            TheCircle.Opacity = 1;
            TheCircle.StrokeThickness = 3;
            TheCircle.Stroke = circleBrush;
            CircleScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            CircleScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            this.Opacity = isDown ? 0.95 : 0.7;
            CircleScale.ScaleX = CircleScale.ScaleY = StartScale;

            var seconds = isDown ? durationSeconds : durationSeconds * UpDurationRatio;
            var storyboard = BuildStoryboard(seconds, easing);
            storyboard.Begin(this);

            this.Show();
        }

        /// <summary>
        /// 开始按住提示：以较小的环贴住光标，并轻微呼吸。
        /// </summary>
        public void BeginHold(Brush circleBrush, int frameRate, bool breathing)
        {
            this.LastLiveTime = Environment.TickCount;
            IsIdle = false;
            _isHolding = true;
            _holdBreathing = breathing;
            _frameRate = NormalizeFrameRate(frameRate);
            this.Opacity = 1;

            TheCircle.BeginAnimation(OpacityProperty, null);
            TheCircle.BeginAnimation(Shape.StrokeThicknessProperty, null);
            TheCircle.Stroke = circleBrush;
            TheCircle.StrokeThickness = 4.5;
            TheCircle.Opacity = 0.68;

            CircleScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            CircleScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            CircleScale.ScaleX = CircleScale.ScaleY = HoldStartScale;

            // 先以稳定的按住尺寸显示，再做轻微明暗呼吸。
            // 避免首次出现时从最小缩放到最大，造成“慢半拍”的错觉。
            this.Show();
            if (breathing)
            {
                StartHoldPulse();
            }
        }

        public void SetFrameRate(int frameRate)
        {
            var normalized = NormalizeFrameRate(frameRate);
            if (_frameRate == normalized)
            {
                return;
            }
            _frameRate = normalized;
            if (_isHolding && _holdBreathing)
            {
                StartHoldPulse();
            }
        }

        private void StartHoldPulse()
        {
            CircleScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            CircleScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            CircleScale.ScaleX = CircleScale.ScaleY = HoldStartScale;
            TheCircle.BeginAnimation(OpacityProperty, null);
            TheCircle.Opacity = 0.68;

            var scalePulse = new DoubleAnimation(
                HoldStartScale * 0.985,
                HoldStartScale * 1.025,
                new Duration(TimeSpan.FromMilliseconds(900)))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            Timeline.SetDesiredFrameRate(scalePulse, _frameRate);
            CircleScale.BeginAnimation(ScaleTransform.ScaleXProperty, scalePulse);
            CircleScale.BeginAnimation(ScaleTransform.ScaleYProperty, scalePulse);

            var opacityPulse = new DoubleAnimation(
                0.56,
                0.76,
                new Duration(TimeSpan.FromMilliseconds(900)))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            Timeline.SetDesiredFrameRate(opacityPulse, _frameRate);
            TheCircle.BeginAnimation(OpacityProperty, opacityPulse);
        }

        /// <summary>
        /// 松开时把按住环扩散出去，并回收窗口。
        /// </summary>
        public void FinishHold(double durationSeconds, IEasingFunction easing, Action completed)
        {
            IsIdle = false;
            _isHolding = false;
            var duration = new Duration(TimeSpan.FromSeconds(Math.Max(0.05, durationSeconds)));

            TheCircle.BeginAnimation(OpacityProperty, null);
            TheCircle.Opacity = 0.68;
            CircleScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            CircleScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            TheCircle.BeginAnimation(Shape.StrokeThicknessProperty, null);
            TheCircle.StrokeThickness = 4.5;

            // 与普通点击波纹保持一致：缩放使用设置中的扩散样式，透明度线性淡出。
            var fade = new DoubleAnimation(0, duration);
            Timeline.SetDesiredFrameRate(fade, _frameRate);

            var grow = new DoubleAnimation(1, duration)
            {
                EasingFunction = easing
            };
            Timeline.SetDesiredFrameRate(grow, _frameRate);

            var stroke = new DoubleAnimation(3, duration);
            Timeline.SetDesiredFrameRate(stroke, _frameRate);

            TheCircle.BeginAnimation(OpacityProperty, fade);
            CircleScale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
            CircleScale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
            TheCircle.BeginAnimation(Shape.StrokeThicknessProperty, stroke);

            fade.Completed += (s, e) =>
            {
                IsIdle = true;
                this.Opacity = 0;
                completed?.Invoke();
            };
        }

        // 每次播放按当前设置构建（点击频率低，无 GC 压力），时长可随设置实时变化
        private Storyboard BuildStoryboard(double seconds, IEasingFunction easing)
        {
            var sb = new Storyboard { FillBehavior = FillBehavior.Stop };

            sb.Children.Add(CreateScaleAnimation("ScaleX", seconds, easing));
            sb.Children.Add(CreateScaleAnimation("ScaleY", seconds, easing));

            var fade = new DoubleAnimation(toValue: 0, new Duration(TimeSpan.FromSeconds(seconds)));
            Timeline.SetDesiredFrameRate(fade, _frameRate);
            Storyboard.SetTarget(fade, TheCircle);
            Storyboard.SetTargetProperty(fade, new PropertyPath("Opacity"));
            sb.Children.Add(fade);

            sb.Completed += (s, e) =>
            {
                CircleScale.ScaleX = CircleScale.ScaleY = StartScale;
                this.Opacity = 0;
                IsIdle = true;
            };

            return sb;
        }

        private DoubleAnimation CreateScaleAnimation(string property, double seconds, IEasingFunction easing)
        {
            var anim = new DoubleAnimation(toValue: 1, new Duration(TimeSpan.FromSeconds(seconds)));
            Timeline.SetDesiredFrameRate(anim, _frameRate);
            anim.EasingFunction = easing;
            Storyboard.SetTargetName(anim, "CircleScale");
            Storyboard.SetTargetProperty(anim, new PropertyPath(property));
            return anim;
        }

        private static int NormalizeFrameRate(int frameRate)
        {
            return Math.Max(30, Math.Min(MaxFrameRate, frameRate <= 0 ? MaxFrameRate : frameRate));
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            WindowHelper.SetWindowExTransparent(new WindowInteropHelper(this).Handle);
        }
    }
}
