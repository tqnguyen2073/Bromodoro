using System.IO;
using System.Media;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Bromodoro;

public partial class App : Application
{
    // One instance per data folder, so a test copy can run beside the real one.
    private static readonly string InstanceName =
        "Bromodoro." + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(Store.DefaultFolder).ToUpperInvariant())));

    private readonly Store _store = new(Store.DefaultFolder);
    private EventWaitHandle? _openPanel;
    private AppData _data = null!;
    private PomodoroTimer _timer = null!;
    private TaskbarWidget _widget = null!;
    private DateTime _lastSave;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Launching a second copy just opens the panel of the one already running.
        _openPanel = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceName, out bool first);
        if (!first)
        {
            _openPanel.Set();
            Shutdown();
            return;
        }
        ThreadPool.RegisterWaitForSingleObject(_openPanel,
            (_, _) => Dispatcher.BeginInvoke(() => _widget.OpenPanel()), null, Timeout.Infinite, executeOnlyOnce: false);

        // These windows are tiny; drawing them without the GPU halves memory use at no CPU cost.
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

        _data = _store.Load();
        _timer = new PomodoroTimer(_data, TimeProvider.System);
        if (WindowsSettings.StartsWithWindows) WindowsSettings.StartsWithWindows = true; // the exe may have moved

        Theme.Apply(_timer.Phase);
        _widget = new TaskbarWidget(_data.Settings, _timer);
        _widget.SettingsChanged += Save;
        _widget.Show();

        _timer.Changed += () =>
        {
            Theme.Apply(_timer.Phase);
            Save();
        };
        _timer.PhaseEnded += _ =>
        {
            if (_data.Settings.PlaySound) PlayChime();
        };

        SystemEvents.UserPreferenceChanged += OnPreferenceChanged;
        SessionEnding += (_, _) => Save();

        DispatcherTimer ticker = new() { Interval = TimeSpan.FromMilliseconds(250) };
        ticker.Tick += (_, _) =>
        {
            _timer.Tick();
            _widget.Refresh();
            // A crash or power cut then costs seconds, not the session.
            if (_timer.IsRunning && DateTime.UtcNow - _lastSave > TimeSpan.FromSeconds(15)) Save();
        };
        ticker.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_widget is not null)
        {
            SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
            _timer.Tick();
            Save();
            _widget.Close(); // gives the taskbar its room back
        }
        base.OnExit(e);
    }

    private void Save()
    {
        _lastSave = DateTime.UtcNow;
        _store.Save(_data);
    }

    private void OnPreferenceChanged(object sender, UserPreferenceChangedEventArgs e) =>
        Dispatcher.BeginInvoke(() => Theme.Apply(_timer.Phase));

    private static void PlayChime()
    {
        string chime = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Media", "Windows Notify Calendar.wav");
        if (File.Exists(chime)) new SoundPlayer(chime).Play();
        else SystemSounds.Asterisk.Play();
    }
}
