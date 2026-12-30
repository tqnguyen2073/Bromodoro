using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace Bromodoro;

/// <summary>
/// The timer on the taskbar. Windows 11 has no API for putting things there, so this is a small
/// always-on-top window that follows the taskbar and hides whenever the taskbar is hidden. It never
/// covers taskbar buttons: it sits either in the empty stretch left of Start, or on the right in
/// room that <see cref="TraySlot"/> makes for it.
/// </summary>
public partial class TaskbarWidget : Window
{
    private const double EdgeGap = 8;
    private const int DragThreshold = 4, SnapDistance = 16;
    private static readonly TimeSpan ScanInterval = TimeSpan.FromSeconds(5);

    private readonly Settings _settings;
    private readonly PomodoroTimer _timer;
    private readonly Alarm _alarm;
    private readonly Flyout _panel;
    private readonly Taskbar.WinEventProc _onForeground, _onReorder; // fields, so they are not collected while hooked
    private nint _handle, _foregroundHook, _reorderHook;
    private TaskbarState? _bar;
    private TraySlot? _slot;

    /// <summary>Empty taskbar left of Start, as of the last scan.</summary>
    private (int Left, int Right)? _zone;
    private bool _scanned, _scanning;
    private DateTime _lastScan;

    private bool _pressed, _dragging;
    private int _pressX, _grabX;

    /// <summary>A phase ended and the user has not reacted yet.</summary>
    private bool _attention;

    public event Action? SettingsChanged;

    public TaskbarWidget(Settings settings, PomodoroTimer timer, Alarm alarm)
    {
        InitializeComponent();
        _settings = settings;
        _timer = timer;
        _alarm = alarm;
        _onForeground = (_, _, _, _, _, _, _) => FollowTaskbar();
        // A click on the taskbar raises it over the widget, just after it comes to the foreground.
        // Undo that at once, or the widget flashes.
        _onReorder = (_, _, window, _, _, _, _) =>
        {
            if (IsVisible && window == Taskbar.Desktop) Taskbar.KeepAbove(_handle);
        };

        _panel = new Flyout(settings, timer, alarm);
        _panel.SettingsChanged += () =>
        {
            FollowTaskbar();
            Refresh();
            SettingsChanged?.Invoke();
        };

        timer.Changed += () =>
        {
            if (!timer.AwaitingStart) _attention = false;
            Refresh();
        };
        timer.PhaseEnded += finished =>
        {
            _attention = timer.AwaitingStart;
            Refresh();
            // Nothing pops up over a full-screen video, game or presentation.
            if (_bar is { Visible: true } bar) _panel.ShowNotice(finished, Taskbar.BoundsOf(_handle), bar);
        };
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _handle = new WindowInteropHelper(this).Handle;
        Taskbar.MakeUnobtrusive(_handle);
        _slot = new TraySlot(_handle);
        _foregroundHook = Taskbar.WatchForeground(_onForeground);
        _reorderHook = Taskbar.WatchReorder(_onReorder);
        SizeChanged += (_, _) => FollowTaskbar();
        Refresh();
    }

    protected override void OnClosed(EventArgs e)
    {
        Taskbar.StopWatching(_foregroundHook);
        Taskbar.StopWatching(_reorderHook);
        _slot?.Dispose();
        base.OnClosed(e);
    }

    public void OpenPanel()
    {
        FollowTaskbar();
        if (_bar is null) return;
        _attention = false;
        _alarm.Stop();
        Refresh();
        _panel.ShowFull(Taskbar.BoundsOf(_handle), _bar);
    }

    /// <summary>Called several times a second: updates the text and keeps up with the taskbar.</summary>
    public void Refresh()
    {
        TimeText.Text = Display.Time(_timer.Remaining);
        LabelText.Text = _timer.Phase == Phase.Focus
            ? string.Format(Strings.Current.FocusCount, _timer.FocusDone % _settings.SessionsPerLongBreak + 1, _settings.SessionsPerLongBreak)
            : Display.Name(_timer.Phase);
        // Whole seconds, so the ring redraws once a second like the text.
        Ring.Value = Math.Ceiling(_timer.Remaining.TotalSeconds) / _timer.Total.TotalSeconds;
        Glyph.Text = _timer.IsRunning ? Display.PauseGlyph : Display.PlayGlyph;

        string action = _timer.IsRunning ? Strings.Current.Pause : Strings.Current.Start;
        if (!Equals(PlayButton.ToolTip, action))
        {
            PlayButton.ToolTip = action;
            AutomationProperties.SetName(PlayButton, action);
        }
        AutomationProperties.SetName(PanelButton, Strings.Current.OpenPanel);

        ShowAttention();
        _panel.Refresh();
        FollowTaskbar();
    }

    private void ShowAttention()
    {
        if (_attention == (Plate.ReadLocalValue(Border.BackgroundProperty) != DependencyProperty.UnsetValue)) return;
        if (_attention)
        {
            Plate.SetResourceReference(Border.BackgroundProperty, "Accent");
            foreach (TextBlock text in new[] { TimeText, LabelText })
                text.SetResourceReference(TextBlock.ForegroundProperty, "OnAccent");
            Ring.SetResourceReference(ProgressRing.FillProperty, "OnAccent");
        }
        else
        {
            Plate.ClearValue(Border.BackgroundProperty); // back to the hover style
            TimeText.SetResourceReference(TextBlock.ForegroundProperty, "Text");
            LabelText.SetResourceReference(TextBlock.ForegroundProperty, "TextMuted");
            Ring.SetResourceReference(ProgressRing.FillProperty, "Accent");
        }
    }

    private void FollowTaskbar()
    {
        if (_handle == 0) return;
        _bar = Taskbar.Read(_handle);
        if (_bar is not { Visible: true } bar)
        {
            if (IsVisible) Hide();
            return;
        }

        double scale = VisualTreeHelper.GetDpi(this).DpiScaleY;
        double height = bar.Bounds.Height / scale;
        if (Math.Abs(Height - height) > 0.5) Height = height;

        if (!_dragging)
        {
            if (RestingX(bar, scale) is not { } x) return; // room is still being made
            Taskbar.Rect now = Taskbar.BoundsOf(_handle);
            if (now.Left != x || now.Top != bar.Bounds.Top) Taskbar.Move(_handle, x, bar.Bounds.Top);
        }

        if (!IsVisible) Show();
        Taskbar.KeepAbove(_handle);
    }

    private int? RestingX(TaskbarState bar, double scale)
    {
        int width = Taskbar.BoundsOf(_handle).Width;
        if (_settings.Anchor != WidgetAnchor.Clock)
        {
            if (!_scanning && DateTime.UtcNow - _lastScan > ScanInterval) Scan();
            if (!_scanned) return null;
            if (_zone is { } zone && zone.Right - zone.Left >= width)
            {
                _slot!.Release();
                Plate.MinWidth = 0;
                int wanted = _settings.Anchor == WidgetAnchor.Custom
                    ? bar.Bounds.Left + (int)(_settings.CustomOffset * scale)
                    : zone.Left + (int)(EdgeGap * scale);
                return Math.Clamp(wanted, zone.Left, zone.Right - width);
            }
        }

        // On the right by choice, or because the left has no room.
        if (_slot!.Reserve() is { } room)
        {
            Plate.MinWidth = room.Width / scale; // fill it, so the blank icons cannot be clicked
            return room.Left;
        }
        return _slot.Failed ? bar.ClockLeft - width : null;
    }

    private async void Scan()
    {
        _scanning = true;
        _zone = await Task.Run(TaskbarButtons.FreeZone);
        _lastScan = DateTime.UtcNow;
        _scanning = false;
        _scanned = true;
        FollowTaskbar();
    }

    private void OnPlayClick(object sender, RoutedEventArgs e)
    {
        _panel.HideNotice();
        _timer.Toggle();
    }

    private void OnPanelClick(object sender, RoutedEventArgs e) => TogglePanel();
    private void OnRightClick(object sender, MouseButtonEventArgs e) => TogglePanel();

    private void TogglePanel()
    {
        if (_panel.IsFullyOpen) _panel.Hide();
        else OpenPanel();
    }

    private void OnDragStart(object sender, MouseButtonEventArgs e)
    {
        _pressed = true;
        _pressX = Taskbar.Cursor.X;
        _grabX = _pressX - Taskbar.BoundsOf(_handle).Left;
    }

    private void OnDragMove(object sender, MouseEventArgs e)
    {
        if (!_pressed || e.LeftButton != MouseButtonState.Pressed || _bar is null) return;
        int x = Taskbar.Cursor.X;
        if (!_dragging && Math.Abs(x - _pressX) < DragThreshold) return;
        if (!_dragging) _panel.Hide();
        _dragging = true;
        int left = Math.Clamp(x - _grabX, _bar.Bounds.Left, _bar.Bounds.Right - Taskbar.BoundsOf(_handle).Width);
        Taskbar.Move(_handle, left, _bar.Bounds.Top);
    }

    private async void OnDragEnd(object sender, MouseButtonEventArgs e)
    {
        _pressed = false;
        if (!_dragging) return;
        e.Handled = true; // a drag is not a click
        PanelButton.ReleaseMouseCapture();

        // Dropped left of Start, the timer stays put. Anywhere else it takes its own place on the
        // right, because dropping it on top of buttons would hide them.
        _zone = await Task.Run(TaskbarButtons.FreeZone);
        _scanned = true;
        _dragging = false;
        if (_bar is null) return;

        double scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        Taskbar.Rect me = Taskbar.BoundsOf(_handle);
        if (_zone is not { } zone || me.Left + me.Width / 2 > zone.Right)
        {
            _settings.Anchor = WidgetAnchor.Clock;
        }
        else if (me.Left - zone.Left < SnapDistance * scale)
        {
            _settings.Anchor = WidgetAnchor.Left;
        }
        else
        {
            _settings.Anchor = WidgetAnchor.Custom;
            _settings.CustomOffset = (me.Left - _bar.Bounds.Left) / scale;
        }
        FollowTaskbar();
        SettingsChanged?.Invoke();
    }
}
