using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ClickShow;
using Point = System.Drawing.Point;
using Rectangle = System.Drawing.Rectangle;

namespace TrailLab;

public partial class MainWindow : Window
{
    private const double Limit = 8;
    private readonly TrailSample[] _samples = new TrailSample[32768];
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private readonly Stopwatch _clock = new();
    private int _count, _from, _updates;
    private double _firstTime, _dpi, _nextStats;
    private Rectangle _area;
    private Replay _replay;
    private bool _playing;

    [STAThread]
    public static int Main(string[] args) =>
        args is ["--self-check"] ? Replay.SelfCheck() : new Application().Run(new MainWindow());

    public MainWindow()
    {
        InitializeComponent();
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        _timer.Tick += (_, _) => CaptureStatus();
        Pad.MouseLeave += (_, _) => Finish("已移出测试区");
        Pad.LostKeyboardFocus += (_, _) => Finish("测试区失焦");
        Pad.SizeChanged += (_, _) => Finish("测试区尺寸改变");
        Pad.IsVisibleChanged += (_, _) => { if (!Pad.IsVisible) Finish("测试区不可见"); };
        LocationChanged += (_, _) => Finish("窗口移动");
        DpiChanged += (_, _) => Finish("显示缩放改变");
        Deactivated += (_, _) => Interrupt("窗口失焦");
        StateChanged += (_, _) => Interrupt("窗口状态改变");
        IsVisibleChanged += (_, _) => { if (!IsVisible) Interrupt("窗口不可见"); };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Interrupt("手动停止"); };
        Closed += (_, _) => Reset();
        Reset();
    }

    private void Controls()
    {
        bool ready = _replay != null;
        Start.IsEnabled = !ready && !_timer.IsEnabled;
        Stop.IsEnabled = _timer.IsEnabled;
        Clear.IsEnabled = ready || _timer.IsEnabled;
        Play.IsEnabled = Follow.IsEnabled = ready;
        Play.Content = _playing ? "暂停" : !ready || _replay.Frame == 0 ? "回放" :
            _replay.Frame == _replay.LastFrame ? "重播" : "继续";
        Rewind.IsEnabled = ready && (_playing || _replay.Frame > 0);
        Step.IsEnabled = ready && !_playing && _replay.Frame < _replay.LastFrame;
        Slow.IsEnabled = !_playing;
    }

    private bool CanRecord => IsActive && WindowState != WindowState.Minimized && Pad.IsVisible &&
                              Pad.IsKeyboardFocused && Pad.ActualWidth > 0 && Pad.ActualHeight > 0;

    private void StartClick(object sender, RoutedEventArgs e)
    {
        if (_timer.IsEnabled || _replay != null) return;
        if (!Pad.Focus() || !CanRecord)
        {
            Status.Text = "测试区未获得焦点，没有开始采集。";
            return;
        }
        _dpi = VisualTreeHelper.GetDpi(Pad).DpiScaleX;
        _area = new Rectangle(0, 0, (int)Math.Ceiling(Pad.ActualWidth * _dpi),
            (int)Math.Ceiling(Pad.ActualHeight * _dpi));
        Prompt.Text = "采集中 · 移出深色区域或按 Esc 即停止";
        Prompt.Foreground = Brushes.LightSalmon;
        _clock.Restart();
        _timer.Start();
        Pad.MouseMove += Record;
        Controls();
        CaptureStatus();
    }

    private void CaptureStatus()
    {
        double time = _clock.Elapsed.TotalSeconds;
        if (!CanRecord || time >= Limit) { Finish(time >= Limit ? "达到时限" : "测试区失焦"); return; }
        Progress.Value = time / Limit;
        Status.Text = $"正在采集   ·   剩余 {Limit - time:F1} 秒   ·   {_count} 个移动样本";
    }

    private void Record(object sender, MouseEventArgs e)
    {
        if (!_timer.IsEnabled) return;
        double time = _clock.Elapsed.TotalSeconds;
        if (time >= Limit) { Finish("达到时限"); return; }
        if (!CanRecord || !Pad.IsMouseOver || e.MouseDevice.Captured != null)
        {
            Finish("测试区失去输入");
            return;
        }
        if (e.StylusDevice != null) return;
        var p = e.GetPosition(Pad);
        if (!(p.X >= 0 && p.X < Pad.ActualWidth && p.Y >= 0 && p.Y < Pad.ActualHeight))
        {
            Finish("已移出测试区");
            return;
        }
        // 分数缩放下直接截断会把浮点舍入误差变成一像素抖动。
        var point = new Point(Math.Min(_area.Width - 1, (int)Math.Round(p.X * _dpi)),
            Math.Min(_area.Height - 1, (int)Math.Round(p.Y * _dpi)));
        if (_count == 0) _firstTime = time;
        double t = time - _firstTime;
        if (_count > 0 && (point == _samples[_count - 1].Point || t <= _samples[_count - 1].Time)) return;
        _samples[_count++] = new TrailSample(point, t);
        if (_count == _samples.Length) Finish("达到样本上限");
    }

    private void Disarm()
    {
        Pad.MouseMove -= Record;
        _timer.Stop();
        _clock.Stop();
    }

    private void Finish(string reason)
    {
        if (!_timer.IsEnabled) return;
        Disarm();
        if (_count < 2)
        {
            Reset();
            Status.Text = $"{reason} · 移动样本不足，请重新开始。";
            return;
        }
        Pad.Visibility = Visibility.Collapsed;
        Views.Visibility = Visibility.Visible;
        PrepareReplay();
        Status.Text = $"{reason} · {_count} 点 / {_samples[_count - 1].Time:F3} 秒。点击「回放」对照，清空后可重新采集。";
    }

    private void PrepareReplay()
    {
        _replay = new Replay(_samples, _count, _area, _dpi);
        _replay.AdvanceTo(0);
        Views.Children.Clear();
        foreach (var variant in _replay.Variants) Views.Children.Add(new LaneView(_replay, variant));
        _updates = 0;
        Controls();
        ShowFrame();
    }

    private void PlayClick(object sender, RoutedEventArgs e)
    {
        if (_playing) { Pause(); return; }
        if (_replay.Frame == _replay.LastFrame) PrepareReplay();
        _playing = true;
        _from = _replay.Frame;
        _updates = 0;
        _nextStats = 0;
        _clock.Restart();
        CompositionTarget.Rendering += Render;
        Controls();
    }

    private void Render(object sender, EventArgs e)
    {
        if (!IsActive || !IsVisible || WindowState == WindowState.Minimized) { Pause(); return; }
        double elapsed = _clock.Elapsed.TotalSeconds;
        int target = _from + (int)(elapsed * Replay.Hz * (Slow.IsChecked == true ? .25 : 1));
        if (target <= _replay.Frame) return;
        _replay.AdvanceTo(Math.Min(target, _replay.Frame + 8));
        _updates++;
        if (_replay.Frame == _replay.LastFrame) { Pause(); return; }
        ShowFrame(elapsed >= _nextStats);
    }

    private void ShowFrame(bool stats = true)
    {
        foreach (LaneView view in Views.Children) view.ShowFrame(Follow.IsChecked == true, stats);
        Progress.Value = (double)_replay.Frame / _replay.LastFrame;
        if (!stats) return;
        double elapsed = _clock.Elapsed.TotalSeconds;
        _nextStats = elapsed + .15;
        string rate = _updates > 0 && elapsed > .25 ? $"   ·   WPF 更新 {_updates / elapsed:F1} 次/秒" : "";
        string state = _playing ? "回放中" : _replay.Frame == _replay.LastFrame ? "回放结束" : "已暂停";
        Status.Text = $"{state}   ·   {_count} 点   ·   {_replay.Frame / (double)Replay.Hz:F3} 秒" +
                      $"   ·   第 {_replay.Frame + 1}/{_replay.LastFrame + 1} 步{rate}";
    }

    private void Pause()
    {
        if (!_playing) return;
        CompositionTarget.Rendering -= Render;
        _clock.Stop();
        _playing = false;
        Controls();
        ShowFrame();
    }

    private void Interrupt(string reason)
    {
        Finish(reason);
        Pause();
    }

    private void Reset()
    {
        Disarm();
        Pause();
        Array.Clear(_samples);
        _clock.Reset();
        _count = _updates = _from = 0;
        _firstTime = _nextStats = 0;
        _replay = null;
        Views.Children.Clear();
        Views.Visibility = Visibility.Collapsed;
        Pad.Visibility = Visibility.Visible;
        Progress.Value = 0;
        Prompt.Foreground = Brushes.PaleTurquoise;
        Prompt.Text = "点击「开始采集」，再移入这块深色区域";
        Status.Text = "未采集 · 不读取区域外的位置，不保存轨迹。";
        Controls();
    }

    private void RewindClick(object sender, RoutedEventArgs e) { Pause(); PrepareReplay(); }
    private void StepClick(object sender, RoutedEventArgs e)
    {
        _updates = 0;
        _replay.AdvanceTo(_replay.Frame + 1);
        Controls();
        ShowFrame();
    }
    private void FollowClick(object sender, RoutedEventArgs e) => ShowFrame();
    private void StopClick(object sender, RoutedEventArgs e) => Finish("手动停止");
    private void ClearClick(object sender, RoutedEventArgs e) => Reset();
}
