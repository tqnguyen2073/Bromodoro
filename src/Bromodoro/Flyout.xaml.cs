using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;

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

    /// <summary>Something set by turning the rim: a number, or a position in a list.</summary>
    private sealed record Choice(Chamber Chamber, Func<string> Name, Dial Dial, Func<int> Get, Action<int> Set)
    {
        public Func<string> Unit { get; init; } = () => "";

        /// <summary>Turns a list position into its name; null for plain numbers.</summary>
        public Func<int, string>? Item { get; init; }

        /// <summary>The phase whose length this is, if any.</summary>
        public Phase? Phase { get; init; }

        /// <summary>Lets the user hear a new setting.</summary>
        public Action? Preview { get; init; }

        public string Text(int value) => Item?.Invoke(value) ?? value.ToString();
    }

    private readonly Settings _settings;
    private readonly PomodoroTimer _timer;
    private readonly DispatcherTimer _noticeTimeout = new() { Interval = TimeSpan.FromSeconds(10) };
    private readonly nint _handle;
    private readonly Alarm _alarm;
    private readonly List<Choice> _choices = [];
    private readonly List<Action> _labels = []; // run again when the language changes
    private readonly Choice _alarmChoice;
    private readonly Chamber _autoFocus, _autoBreaks, _startup, _place;
    private bool _loading, _unsaved, _choosingFile;
    private Choice? _dialing;
    private string _typed = "";
    private Chamber? _hovered;
    private Phase? _justFinished;
    private Taskbar.Rect _widget;
    private TaskbarState? _bar;

    public event Action? SettingsChanged;

    public Flyout(Settings settings, PomodoroTimer timer, Alarm alarm)
    {
        InitializeComponent();
        _settings = settings;
        _timer = timer;
        _alarm = alarm;

        // Clockwise from the top: lengths, then sound, then the app itself, then the switches.
        AddLength(0, Phase.Focus, Settings.MaxFocusMinutes, () => _settings.FocusMinutes, v => _settings.FocusMinutes = v);
        AddLength(1, Phase.ShortBreak, Settings.MaxBreakMinutes, () => _settings.ShortBreakMinutes, v => _settings.ShortBreakMinutes = v);
        AddLength(2, Phase.LongBreak, Settings.MaxBreakMinutes, () => _settings.LongBreakMinutes, v => _settings.LongBreakMinutes = v);
        AddChoice(3, "", () => Strings.Current.Sessions, new Dial(12, 1, Settings.MaxSessions),
            () => _settings.SessionsPerLongBreak, v => _settings.SessionsPerLongBreak = v, c => c with { Unit = () => Strings.Current.UnitSessions });
        AddChoice(4, "", () => Strings.Current.Volume, new Dial(Settings.MaxVolume, 0, Settings.MaxVolume),
            () => _settings.Volume, v => _settings.Volume = v, c => c with { Unit = () => "%", Preview = _alarm.Play });
        _alarmChoice = AddList(5, "\uEA8F", () => Strings.Current.Alarm, Enum.GetValues<AlarmSound>().Length, v => Strings.Current.NameOf((AlarmSound)v),
            () => (int)_settings.Alarm, v => _settings.Alarm = (AlarmSound)v, _alarm.Play);
        AddAction(6, "\uE7E8", () => Strings.Current.Quit, () => Strings.Current.QuitLong, () => Application.Current.Shutdown());
        AddList(7, "\uE774", () => Strings.Current.Language, Strings.All.Count, v => Strings.All[v].LanguageName,
            () => Strings.All.ToList().IndexOf(Strings.Current), SetLanguage, null);
        _place = AddAction(8, "\uE7C4", () => Strings.Current.Place, () => "", SwitchSides);
        _startup = AddSwitch(9, "\uE770", () => Strings.Current.AtSignIn, () => Strings.Current.AtSignInLong, on => WindowsSettings.StartsWithWindows = on);
        _autoBreaks = AddSwitch(10, "\uEC32", () => Strings.Current.AutoBreak, () => Strings.Current.AutoBreakLong, on => _settings.AutoStartBreaks = on);
        _autoFocus = AddSwitch(11, "\uE945", () => Strings.Current.AutoFocus, () => Strings.Current.AutoFocusLong, on => _settings.AutoStartFocus = on);
        ShowLabels();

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
            Phase.Focus => Strings.Current.FocusDone,
            _ => Strings.Current.BreakOver,
        };
        TimeText.Text = Display.Time(_timer.Remaining);
        DayTotal today = _timer.Today;
        InfoText.Text = _hovered is not null ? _hovered.Description
            : IsNotice ? (focus ? Strings.Current.ReadyToFocus : Strings.Current.TimeForBreak)
            : today.Sessions == 0 ? Strings.Current.NoneToday
            : string.Format(Strings.Current.DoneToday, today.Sessions, Display.Minutes(today.Minutes));

        PlayButton.Content = _timer.IsRunning ? Display.PauseGlyph : Display.PlayGlyph;
        Describe(PlayButton, _timer.IsRunning ? Strings.Current.Pause : _timer.IsStarted ? Strings.Current.Resume : focus ? Strings.Current.StartFocus : Strings.Current.StartBreak);
        Describe(SkipButton, focus ? Strings.Current.SkipFocus : Strings.Current.SkipBreak);
        // Once the timer is back to full, the same button clears the seeds. Not on a notice, where
        // a stray click would lose the count.
        bool startOver = _timer.CanStartOver && !IsNotice;
        ResetButton.IsEnabled = _timer.IsStarted || startOver;
        ResetButton.Content = startOver ? Display.StartOverGlyph : Display.ResetGlyph;
        Describe(ResetButton, startOver ? Strings.Current.StartOver : Strings.Current.Reset);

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

    private Chamber AddChamber(int position, string glyph, Func<string> caption, Func<string> description, bool isSwitch)
    {
        const double sweep = 30;
        double side = 2 * (FullRadius + Margins);
        Point center = new(side / 2, side / 2);
        Point middle = Shapes.At(new Point(), (ChamberInner + ChamberOuter) / 2 + 1, position * sweep);
        Chamber chamber = new()
        {
            Shape = Shapes.Chamber(center, ChamberInner, ChamberOuter, position * sweep, sweep, gap: 6, corner: 11),
            Offset = new TranslateTransform(middle.X, middle.Y),
            Glyph = glyph,
            IsSwitch = isSwitch,
        };
        chamber.MouseEnter += (_, _) => Hover(chamber);
        chamber.MouseLeave += (_, _) => Hover(null);
        chamber.GotKeyboardFocus += (_, _) => SetShowsFocus(chamber, InputManager.Current.MostRecentInputDevice is KeyboardDevice);
        chamber.LostKeyboardFocus += (_, _) => SetShowsFocus(chamber, false);
        Chambers.Children.Add(chamber);
        _labels.Add(() =>
        {
            chamber.Caption = caption();
            chamber.Description = description();
        });
        return chamber;
    }

    private void AddLength(int position, Phase phase, int max, Func<int> get, Action<int> set) =>
        AddChoice(position, "", () => Display.Name(phase), new Dial(60, 1, max), get, set,
            c => c with { Phase = phase, Unit = () => _timer.Phase == phase && _timer.IsStarted ? Strings.Current.UnitMinutesNext : Strings.Current.UnitMinutes });

    /// <summary>A list spreads its items evenly around the rim.</summary>
    private Choice AddList(int position, string glyph, Func<string> name, int count, Func<int, string> item, Func<int> get, Action<int> set, Action? preview) =>
        AddChoice(position, glyph, name, new Dial(count, 0, count - 1), get, set, c => c with { Item = item, Preview = preview });

    private Choice AddChoice(int position, string glyph, Func<string> name, Dial dial, Func<int> get, Action<int> set, Func<Choice, Choice> options)
    {
        Chamber chamber = AddChamber(position, glyph, name, name, isSwitch: false);
        Choice choice = options(new Choice(chamber, name, dial, get, set));
        _choices.Add(choice);
        _labels.Add(() => ShowChoice(choice));
        chamber.Click += (_, _) =>
        {
            if (_dialing == choice) StopDialing();
            else StartDialing(choice);
        };
        return choice;
    }

    private Chamber AddAction(int position, string glyph, Func<string> caption, Func<string> description, Action action)
    {
        Chamber chamber = AddChamber(position, glyph, caption, description, isSwitch: false);
        chamber.Click += (_, _) => action();
        return chamber;
    }

    private Chamber AddSwitch(int position, string glyph, Func<string> caption, Func<string> description, Action<bool> set)
    {
        Chamber chamber = AddChamber(position, glyph, caption, description, isSwitch: true);
        void ShowState() => chamber.State = chamber.IsChecked == true ? Strings.Current.On : Strings.Current.Off;
        _labels.Add(ShowState);
        void Changed(bool on)
        {
            ShowState();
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
        foreach (Choice choice in _choices) ShowChoice(choice);
        _autoFocus.IsChecked = _settings.AutoStartFocus;
        _autoBreaks.IsChecked = _settings.AutoStartBreaks;
        _startup.IsChecked = WindowsSettings.StartsWithWindows;
        ShowPlace();
        _loading = false;
    }

    private static void ShowChoice(Choice choice)
    {
        string text = choice.Text(choice.Get());
        if (choice.Item is null) choice.Chamber.Number = text;
        else choice.Chamber.State = text;
        choice.Chamber.Description = $"{choice.Name()}: {text} {choice.Unit()}".TrimEnd();
    }

    private void ShowLabels()
    {
        Language = XmlLanguage.GetLanguage(Strings.Current.Code); // picks the right shapes for shared characters
        foreach (Action label in _labels) label();
        ShowPlace();
        Describe(DoneButton, Strings.Current.Done);
        Describe(LessButton, Strings.Current.Less);
        Describe(MoreButton, Strings.Current.More);
    }

    private void SetLanguage(int index)
    {
        _settings.Language = Strings.All[index].Code;
        Strings.Use(_settings.Language);
        Theme.ApplyFont(Strings.Current.Font);
        ShowLabels();
    }

    private void ShowPlace()
    {
        bool right = _settings.Anchor == WidgetAnchor.Clock;
        _place.State = right ? Strings.Current.Right : Strings.Current.Left;
        _place.Description = right ? Strings.Current.MoveLeft : Strings.Current.MoveRight;
    }

    private void SwitchSides()
    {
        _settings.Anchor = _settings.Anchor == WidgetAnchor.Clock ? WidgetAnchor.Left : WidgetAnchor.Clock;
        ShowPlace();
        SettingsChanged?.Invoke();
    }

    // Dialing

    private void StartDialing(Choice choice)
    {
        StopDialing();
        _dialing = choice;
        choice.Dial.Value = choice.Get();
        choice.Chamber.IsSelected = true;
        bool list = choice.Item is not null;
        DialValue.FontSize = list ? 25 : 50;
        DialValue.Margin = list ? new Thickness(0, 9, 0, 14) : new Thickness(0, -7, 0, -3);
        LessButton.Content = list ? "\uE76B" : "\uE738";
        MoreButton.Content = list ? "\uE76C" : "\uE710";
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
        if (value != d.Get())
        {
            d.Set(value);
            _unsaved = true;
            ShowChoice(d);
        }
        DialName.Text = d.Name();
        DialValue.Text = d.Text(value);
        DialHint.Text = d.Unit();
        bool ownSound = d == _alarmChoice && _settings.Alarm == AlarmSound.Own;
        FileButton.Visibility = ownSound ? Visibility.Visible : Visibility.Collapsed;
        FileButton.Content = File.Exists(_settings.OwnSound) ? Path.GetFileName(_settings.OwnSound) : Strings.Current.ChooseFile;
        Refresh();
    }

    /// <summary>Saves once per gesture rather than for every step of a turn.</summary>
    private void SaveDialed()
    {
        if (!_unsaved) return;
        _unsaved = false;
        SettingsChanged?.Invoke();
        _dialing?.Preview?.Invoke();
    }

    private void OnChooseFile(object sender, RoutedEventArgs e)
    {
        _alarm.Stop();
        OpenFileDialog dialog = new()
        {
            Title = Strings.Current.ChooseFile,
            Filter = $"{Strings.Current.SoundFiles}|*.mp3;*.wav;*.m4a;*.wma;*.aac;*.flac",
        };
        _choosingFile = true; // the dialog takes focus, which would otherwise close the tomato
        bool chosen = dialog.ShowDialog(this) == true;
        _choosingFile = false;
        Activate();
        if (!chosen) return;
        _settings.OwnSound = dialog.FileName;
        _unsaved = true;
        ShowDialed();
        SaveDialed();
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

    /// <summary>Scrolling over a setting picks it and changes it in one go.</summary>
    private void OnWheel(object sender, MouseWheelEventArgs e)
    {
        if (_choices.Find(c => c.Chamber == _hovered) is { } under && under != _dialing) StartDialing(under);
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
        if (_timer.CanStartOver) _timer.StartOver();
        else _timer.Reset();
        HideNotice();
    }

    /// <summary>A double-click resets the timer only; clearing the seeds takes a separate click.</summary>
    private void OnResetTwice(object sender, MouseButtonEventArgs e) => e.Handled = true;

    // Keyboard: arrows or digits set what is being dialed, Esc steps back out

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
        if (_dialing is null or { Item: not null } || e.Text.Length != 1 || !char.IsAsciiDigit(e.Text[0])) return;
        // Typing past the maximum starts a new number.
        string typed = _typed + e.Text;
        _typed = int.Parse(typed) > _dialing.Dial.Maximum ? e.Text : typed;
        SetDialed(int.Parse(_typed));
        SaveDialed();
        e.Handled = true;
    }

    private void OnDeactivated(object? sender, EventArgs e)
    {
        if (_choosingFile) return;
        StopDialing();
        Hide();
    }
}
