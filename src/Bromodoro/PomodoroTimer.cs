namespace Bromodoro;

/// <summary>
/// The Pomodoro cycle, with no UI. The owner calls <see cref="Tick"/> several times a second.
/// </summary>
public sealed class PomodoroTimer
{
    /// <summary>Ticks this far apart mean the computer was asleep.</summary>
    private static readonly TimeSpan SleepGap = TimeSpan.FromMinutes(1);

    private readonly AppData _data;
    private readonly TimeProvider _clock;
    private readonly Session _session;
    private long _lastTick;

    public PomodoroTimer(AppData data, TimeProvider clock)
    {
        _data = data;
        _clock = clock;
        _session = data.Session;
        if (_session.Day != TodayKey) StartOver();
    }

    /// <summary>Started, paused, skipped, reset or moved to another phase.</summary>
    public event Action? Changed;

    /// <summary>A phase ran to zero. The argument is the phase that finished.</summary>
    public event Action<Phase>? PhaseEnded;

    public Phase Phase => _session.Phase;
    public bool IsRunning { get; private set; }
    public bool IsStarted => _session.Started;

    /// <summary>The previous phase ended and this one is waiting for the user to start it.</summary>
    public bool AwaitingStart { get; private set; }

    public int FocusDone => _session.FocusDone;

    // An unstarted phase follows the settings live; a started one keeps the length it began with.
    public TimeSpan Total => IsStarted
        ? TimeSpan.FromSeconds(_session.TotalSeconds)
        : TimeSpan.FromMinutes(_data.Settings.MinutesFor(Phase));

    public TimeSpan Remaining => IsStarted
        ? TimeSpan.FromSeconds(Math.Max(0, _session.RemainingSeconds))
        : Total;

    public DayTotal Today => _data.Days.GetValueOrDefault(TodayKey) ?? new DayTotal();

    private string TodayKey => _clock.GetLocalNow().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    public void Start()
    {
        if (IsRunning) return;
        Begin();
        Changed?.Invoke();
    }

    public void Pause()
    {
        Tick();
        if (!IsRunning) return;
        IsRunning = false;
        Changed?.Invoke();
    }

    public void Toggle()
    {
        if (IsRunning) Pause();
        else Start();
    }

    /// <summary>Puts the current phase back to its full length, stopped.</summary>
    public void Reset()
    {
        IsRunning = false;
        AwaitingStart = false;
        _session.Started = false;
        Changed?.Invoke();
    }

    /// <summary>The current phase is at its full length, but it is not the first focus session.</summary>
    public bool CanStartOver => !IsStarted && (FocusDone > 0 || Phase != Phase.Focus);

    /// <summary>Back to the first focus session, stopped. The day totals and settings stay.</summary>
    public void StartOver()
    {
        MoveTo(Phase.Focus);
        _session.FocusDone = 0;
        _session.Day = TodayKey;
        Changed?.Invoke();
    }

    /// <summary>
    /// Moves on without counting the current phase. The next one starts right away if the timer
    /// was running or was waiting on the user, since skipping then means "get on with it".
    /// </summary>
    public void Skip()
    {
        bool keepGoing = IsRunning || AwaitingStart;
        MoveTo(Phase == Phase.Focus ? Phase.ShortBreak : Phase.Focus);
        if (keepGoing) Begin();
        Changed?.Invoke();
    }

    public void Tick()
    {
        long now = _clock.GetTimestamp();
        TimeSpan elapsed = _clock.GetElapsedTime(_lastTick, now);
        _lastTick = now;

        // Working past midnight carries on; coming back to a stopped or sleeping timer starts over.
        string today = TodayKey;
        if (_session.Day != today && (!IsRunning || elapsed > SleepGap))
        {
            StartOver();
            return;
        }

        if (!IsRunning) return;
        _session.Day = today;

        // Time asleep is not focus time, but it is a perfectly good break.
        if (Phase == Phase.Focus && elapsed > SleepGap)
        {
            IsRunning = false;
            Changed?.Invoke();
            return;
        }

        _session.RemainingSeconds -= elapsed.TotalSeconds;
        if (_session.RemainingSeconds <= 0) Complete();
    }

    private void Begin()
    {
        if (!_session.Started)
        {
            _session.TotalSeconds = _session.RemainingSeconds = Total.TotalSeconds;
            _session.Started = true;
        }
        AwaitingStart = false;
        IsRunning = true;
        _lastTick = _clock.GetTimestamp();
    }

    private void Complete()
    {
        Phase finished = Phase;
        if (finished == Phase.Focus)
        {
            if (!_data.Days.TryGetValue(TodayKey, out DayTotal? day))
                _data.Days[TodayKey] = day = new DayTotal();
            day.Sessions++;
            day.Minutes += _session.TotalSeconds / 60;

            _session.FocusDone++;
            MoveTo(_session.FocusDone >= _data.Settings.SessionsPerLongBreak ? Phase.LongBreak : Phase.ShortBreak);
        }
        else
        {
            MoveTo(Phase.Focus);
        }

        if (Phase == Phase.Focus ? _data.Settings.AutoStartFocus : _data.Settings.AutoStartBreaks) Begin();
        else AwaitingStart = true;

        Changed?.Invoke();
        PhaseEnded?.Invoke(finished);
    }

    private void MoveTo(Phase next)
    {
        if (Phase == Phase.LongBreak) _session.FocusDone = 0;
        _session.Phase = next;
        _session.Started = false;
        IsRunning = false;
        AwaitingStart = false;
    }
}
