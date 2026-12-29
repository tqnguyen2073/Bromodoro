using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Bromodoro;

/// <summary>
/// The tomato above the taskbar. The core holds the timer, each seed chamber around it is a
/// setting, and the lit rim shows the time left or, while a length is being set, works as a dial.
/// When a phase ends only the core appears for a moment, as a notice.
/// </summary>
public partial class Flyout : Window
{
    private const double Gap = 12;
    private const double Margins = 32; // room around the tomato for its stem and shadow
    private const double FullRadius = 230, NoticeRadius = 142;
    private const double ChamberInner = 120, ChamberOuter = 198;

    /// <summary>Set on a chamber focused with the keyboard, so mouse clicks draw no focus outline.</summary>
    public static readonly DependencyProperty ShowsFocusProperty =
        DependencyProperty.RegisterAttached("ShowsFocus", typeof(bool), typeof(Flyout), new PropertyMetadata(false));
    public static bool GetShowsFocus(DependencyObject o) => (bool)o.GetValue(ShowsFocusProperty);
    public static void SetShowsFocus(DependencyObject o, bool value) => o.SetValue(ShowsFocusProperty, value);

    /// <summary>A number that can be dialed on the rim.</summary>
    private sealed record Length(Chamber Chamber, string Name, string Unit, Dial Dial, Func<int> Get, Action<int> Set, Phase? Phase);

    private readonly Settings _settings;
    private readonly PomodoroTimer _timer;
    private readonly DispatcherTimer _noticeTimeout = new() { Interval = TimeSpan.FromSeconds(10) };
    private readonly nint _handle;
    private readonly List<Length> _lengths = [];
    private readonly Chamber _autoFocus, _autoBreaks, _sound, _startup, _place;
    private bool _loading, _unsaved;
    private Length? _dialing;
    private string _typed = "";
    private Chamber? _hovered;
    private Phase? _justFinished;
    private Taskbar.Rect _widget;
    private TaskbarState? _bar;

    public event Action? SettingsChanged;

    public Flyout(Settings settings, PomodoroTimer timer)
    {
        InitializeComponent();
        _settings = settings;
        _timer = timer;

        // Clockwise from the top: lengths on the right, switches on the left.
        AddLength(0, "Focus", "minutes", Settings.MaxFocusMinutes, () => _settings.FocusMinutes, v => _settings.FocusMinutes = v, Phase.Focus);
        AddLength(1, "Short break", "minutes", Settings.MaxBreakMinutes, () => _settings.ShortBreakMinutes, v => _settings.ShortBreakMinutes = v, Phase.ShortBreak);
        AddLength(2, "Long break", "minutes", Settings.MaxBreakMinutes, () => _settings.LongBreakMinutes, v => _settings.LongBreakMinutes = v, Phase.LongBreak);
        AddLength(3, "Sessions", "until the long break", Settings.MaxSessions, () => _settings.SessionsPerLongBreak, v => _settings.SessionsPerLongBreak = v, null);
        AddAction(4, "\uE7E8", "Quit", "Quit Bromodoro", () => Application.Current.Shutdown());
        _place = AddAction(5, "\uE7C4", "Place", "", SwitchSides);
        _startup = AddSwitch(6, "\uE770", "At sign-in", "Open when I sign in", on => WindowsSettings.StartsWithWindows = on);
        _sound = AddSwitch(7, "\uE767", "Sound", "Play a sound when time is up", on => _settings.PlaySound = on);
        _autoBreaks = AddSwitch(8, "\uEC32", "Auto break", "Start breaks automatically", on => _settings.AutoStartBreaks = on);
        _autoFocus = AddSwitch(9, "\uE945", "Auto focus", "Start focus automatically", on => _settings.AutoStartFocus = on);

        _handle = new WindowInteropHelper(this).EnsureHandle();
        SizeChanged += (_, _) => Place();
        _noticeTimeout.Tick += (_, _) =>
        {
            if (!IsMouseOver) HideNotice();
        };
    }

    private bool IsNotice => _justFinished is not null;

    public bool IsFullyOpen => IsVisible && !IsNotice;

    /// <summary>Opens with settings and takes focus; clicking elsewhere closes it.</summary>
    public void ShowFull(Taskbar.Rect widget, TaskbarState bar)
    {
        _justFinished = null;
        StopDialing();
        LoadSettings();
        Resize(FullRadius);
        ShowAt(widget, bar, activate: true);
        PlayButton.Focus();
    }

    /// <summary>Says that a phase ended, without taking focus from what the user is typing in.</summary>
    public void ShowNotice(Phase finished, Taskbar.Rect widget, TaskbarState bar)
    {
        if (IsFullyOpen) return; // the panel already shows it
        _justFinished = finished;
        StopDialing();
        Resize(NoticeRadius);
        ShowAt(widget, bar, activate: false);
        _noticeTimeout.Stop();
        _noticeTimeout.Start();
    }

    public void HideNotice()
    {
        if (IsNotice) Hide();
    }

    private void Resize(double radius)
    {
        Plate.Width = Plate.Height = 2 * (radius + Margins);
        Body.Radius = radius;
        Rim.Radius = radius - 17;
        RimGrip.Width = RimGrip.Height = 2 * radius;
        Chambers.Visibility = radius == FullRadius ? Visibility.Visible : Visibility.Collapsed;
        Body.InvalidateVisual();
        Rim.InvalidateVisual();
    }

    private void ShowAt(Taskbar.Rect widget, TaskbarState bar, bool activate)
    {
        _widget = widget;
        _bar = bar;

        // Shrinks to fit when the screen is short.
        double available = (bar.Monitor.Height - bar.Bounds.Height) / VisualTreeHelper.GetDpi(this).DpiScaleY;
        double fit = Math.Min(1, available / Plate.Height);
        Plate.LayoutTransform = fit < 1 ? new ScaleTransform(fit, fit) : Transform.Identity;

        ShowActivated = activate;
        Show();
        Refresh();
        UpdateLayout();
        Place();
        if (activate) Activate();
        PowerUp();
    }

    /// <summary>The tomato pops open while the rim lights sweep round to the time left.</summary>
    private void PowerUp()
    {
        if (!SystemParameters.ClientAreaAnimation) return;
        CubicEase ease = new() { EasingMode = EasingMode.EaseOut };
        DoubleAnimation Run(double from, double to, int ms) =>
            new(from, to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ease, FillBehavior = FillBehavior.Stop };

        PlateScale.BeginAnimation(ScaleTransform.ScaleXProperty, Run(0.86, 1, 200));
        PlateScale.BeginAnimation(ScaleTransform.ScaleYProperty, Run(0.86, 1, 200));
        Plate.BeginAnimation(OpacityProperty, Run(0, 1, 140));
        Rim.BeginAnimation(RimLights.ValueProperty, Run(0, Rim.Value, 550));
    }

    private void Place()
    {
        if (_bar is null || !IsVisible) return;
        double scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        Taskbar.Rect me = Taskbar.BoundsOf(_handle);
        int edge = (int)((Margins - Gap) * scale); // the clear border may hang over an edge, the tomato not
        int x = _widget.Left + (_widget.Width - me.Width) / 2;
        x = Math.Max(_bar.Monitor.Left - edge, Math.Min(x, _bar.Monitor.Right + edge - me.Width));
        bool barOnTop = _bar.Bounds.Top <= _bar.Monitor.Top;
        int y = barOnTop ? _bar.Bounds.Bottom : _bar.Bounds.Top + edge - me.Height;
        Taskbar.Move(_handle, x, y);
    }

    public void Refresh()
    {
        if (!IsVisible) return;

        bool focus = _timer.Phase == Phase.Focus;
        Heading.Text = _justFinished switch
        {
            null => Display.Name(_timer.Phase),
            Phase.Focus => "Focus done",
            _ => "Break's over",
        };
        TimeText.Text = Display.Time(_timer.Remaining);
        DayTotal today = _timer.Today;
        InfoText.Text = _hovered is not null ? _hovered.Description
            : IsNotice ? (focus ? "Ready to focus?" : "Time for a break")
            : today.Sessions == 0 ? "None done today"
            : $"{today.Sessions} done today, {Display.Minutes(today.Minutes)}";

        PlayButton.Content = _timer.IsRunning ? Display.PauseGlyph : Display.PlayGlyph;
        Describe(PlayButton, _timer.IsRunning ? "Pause" : _timer.IsStarted ? "Resume" : focus ? "Start focus" : "Start break");
        Describe(SkipButton, focus ? "Skip to the break" : "Skip the break");
        ResetButton.IsEnabled = _timer.IsStarted;

        Seeds.Count = _settings.SessionsPerLongBreak;
        Seeds.Done = _timer.FocusDone;

        Rim.Dialing = _dialing is not null;
        Rim.Value = _dialing is { } d
            ? (double)d.Dial.Value / d.Dial.UnitsPerTurn
            : Math.Ceiling(_timer.Remaining.TotalSeconds) / _timer.Total.TotalSeconds;
    }

    private static void Describe(FrameworkElement button, string text)
    {
        if (Equals(button.ToolTip, text)) return;
        button.ToolTip = text;
        AutomationProperties.SetName(button, text);
    }

    // Chambers

    private Chamber AddChamber(int position, string glyph, string caption, string description, bool isSwitch)
    {
        const double sweep = 36;
        double side = 2 * (FullRadius + Margins);
        Point center = new(side / 2, side / 2);
        Point middle = Shapes.At(new Point(), (ChamberInner + ChamberOuter) / 2 + 1, position * sweep);
        Chamber chamber = new()
        {
            Shape = Shapes.Chamber(center, ChamberInner, ChamberOuter, position * sweep, sweep, gap: 6, corner: 11),
            Offset = new TranslateTransform(middle.X, middle.Y),
            Glyph = glyph,
            Caption = caption,
            Description = description,
            IsSwitch = isSwitch,
        };
        chamber.MouseEnter += (_, _) => Hover(chamber);
        chamber.MouseLeave += (_, _) => Hover(null);
        chamber.GotKeyboardFocus += (_, _) => SetShowsFocus(chamber, InputManager.Current.MostRecentInputDevice is KeyboardDevice);
        chamber.LostKeyboardFocus += (_, _) => SetShowsFocus(chamber, false);
        Chambers.Children.Add(chamber);
        return chamber;
    }

    private void AddLength(int position, string name, string unit, int max, Func<int> get, Action<int> set, Phase? phase)
    {
        Chamber chamber = AddChamber(position, "", name, "", isSwitch: false);
        Length length = new(chamber, name, unit, new Dial(phase is null ? 12 : 60, 1, max), get, set, phase);
        _lengths.Add(length);
        chamber.Click += (_, _) =>
        {
            if (_dialing == length) StopDialing();
            else StartDialing(length);
        };
    }

    private Chamber AddAction(int position, string glyph, string caption, string description, Action action)
    {
        Chamber chamber = AddChamber(position, glyph, caption, description, isSwitch: false);
        chamber.Click += (_, _) => action();
        return chamber;
    }

    private Chamber AddSwitch(int position, string glyph, string caption, string description, Action<bool> set)
    {
        Chamber chamber = AddChamber(position, glyph, caption, description, isSwitch: true);
        chamber.State = "Off";
        void Changed(bool on)
        {
            chamber.State = on ? "On" : "Off";
            if (_loading) return;
            set(on);
            SettingsChanged?.Invoke();
        }
        chamber.Checked += (_, _) => Changed(true);
        chamber.Unchecked += (_, _) => Changed(false);
        return chamber;
    }

    private void Hover(Chamber? chamber)
    {
        _hovered = chamber;
        Refresh();
    }

    private void LoadSettings()
    {
        _loading = true;
        foreach (Length length in _lengths) ShowLength(length);
        _autoFocus.IsChecked = _settings.AutoStartFocus;
        _autoBreaks.IsChecked = _settings.AutoStartBreaks;
        _sound.IsChecked = _settings.PlaySound;
        _startup.IsChecked = WindowsSettings.StartsWithWindows;
        ShowPlace();
        _loading = false;
    }

    private static void ShowLength(Length length)
    {
        length.Chamber.Number = length.Get().ToString();
        length.Chamber.Description = $"{length.Name}: {length.Get()} {length.Unit}";
    }

    private void ShowPlace()
    {
        bool right = _settings.Anchor == WidgetAnchor.Clock;
        _place.State = right ? "Right" : "Left";
        _place.Description = right ? "Move the timer to the left" : "Move the timer to the right";
    }

    private void SwitchSides()
    {
        _settings.Anchor = _settings.Anchor == WidgetAnchor.Clock ? WidgetAnchor.Left : WidgetAnchor.Clock;
        ShowPlace();
        SettingsChanged?.Invoke();
    }

    // Dialing a length

    private void StartDialing(Length length)
    {
        StopDialing();
        _dialing = length;
        length.Dial.Value = length.Get();
        length.Chamber.IsSelected = true;
        DialName.Text = length.Name;
        Describe(LessButton, $"Decrease {length.Name}");
        Describe(MoreButton, $"Increase {length.Name}");
        TimerCore.Visibility = Visibility.Collapsed;
        DialCore.Visibility = RimGrip.Visibility = Visibility.Visible;
        ShowDialed();
    }

    private void StopDialing()
    {
        if (_dialing is null) return;
        SaveDialed();
        _dialing.Chamber.IsSelected = false;
        _dialing = null;
        _typed = "";
        TimerCore.Visibility = Visibility.Visible;
        DialCore.Visibility = RimGrip.Visibility = Visibility.Collapsed;
        Refresh();
    }

    private void SetDialed(int value)
    {
        if (_dialing is null) return;
        _dialing.Dial.Value = value;
        ShowDialed();
    }

    private void ShowDialed()
    {
        if (_dialing is not { } d) return;
        int value = d.Dial.Value;
        DialValue.Text = value.ToString();
        DialHint.Text = d.Phase == _timer.Phase && _timer.IsStarted ? "minutes, from the next one" : d.Unit;
        if (value != d.Get())
        {
            d.Set(value);
            _unsaved = true;
            ShowLength(d);
        }
        Refresh();
    }

    /// <summary>Saves once per gesture rather than for every step of a turn.</summary>
    private void SaveDialed()
    {
        if (!_unsaved) return;
        _unsaved = false;
        SettingsChanged?.Invoke();
    }

    private void Step(int by)
    {
        _typed = "";
        if (_dialing is not null) SetDialed(_dialing.Dial.Value + by);
        SaveDialed();
    }

    private void TurnRim(MouseEventArgs e)
    {
        if (_dialing is null) return;
        _typed = "";
        Point center = new(RimGrip.ActualWidth / 2, RimGrip.ActualHeight / 2);
        _dialing.Dial.TurnTo(Dial.AngleOf(e.GetPosition(RimGrip) - center));
        ShowDialed();
    }

    private void OnRimDown(object sender, MouseButtonEventArgs e)
    {
        RimGrip.CaptureMouse();
        TurnRim(e);
    }

    private void OnRimMove(object sender, MouseEventArgs e)
    {
        if (RimGrip.IsMouseCaptured) TurnRim(e);
    }

    private void OnRimUp(object sender, MouseButtonEventArgs e) => RimGrip.ReleaseMouseCapture();
    private void OnRimReleased(object sender, MouseEventArgs e) => SaveDialed();
    private void OnLess(object sender, RoutedEventArgs e) => Step(-1);
    private void OnMore(object sender, RoutedEventArgs e) => Step(1);
    private void OnDone(object sender, RoutedEventArgs e) => StopDialing();

    /// <summary>Scrolling over a length picks it and changes it in one go.</summary>
    private void OnWheel(object sender, MouseWheelEventArgs e)
    {
        if (_lengths.Find(l => l.Chamber == _hovered) is { } under && under != _dialing) StartDialing(under);
        Step(Math.Sign(e.Delta));
    }

    // Timer buttons

    private void OnPlay(object sender, RoutedEventArgs e)
    {
        _timer.Toggle();
        HideNotice();
    }

    private void OnSkip(object sender, RoutedEventArgs e)
    {
        _timer.Skip();
        HideNotice();
    }

    private void OnReset(object sender, RoutedEventArgs e)
    {
        _timer.Reset();
        HideNotice();
    }

    // Keyboard: arrows or digits set the length being dialed, Esc steps back out

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape when _dialing is null: Hide(); break;
            case Key.Escape: StopDialing(); break;
            case Key.Up or Key.Right when _dialing is not null: Step(1); break;
            case Key.Down or Key.Left when _dialing is not null: Step(-1); break;
            default: return;
        }
        e.Handled = true;
    }

    private void OnTextInput(object sender, TextCompositionEventArgs e)
    {
        if (_dialing is null || e.Text.Length != 1 || !char.IsAsciiDigit(e.Text[0])) return;
        // Typing past the maximum starts a new number.
        string typed = _typed + e.Text;
        _typed = int.Parse(typed) > _dialing.Dial.Maximum ? e.Text : typed;
        SetDialed(int.Parse(_typed));
        SaveDialed();
        e.Handled = true;
    }

    private void OnDeactivated(object? sender, EventArgs e)
    {
        StopDialing();
        Hide();
    }
}
