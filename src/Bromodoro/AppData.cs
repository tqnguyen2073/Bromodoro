namespace Bromodoro;

public enum Phase { Focus, ShortBreak, LongBreak }

/// <summary>
/// Clock is the right side, next to the tray icons. Left and Custom apply while there is empty
/// taskbar left of Start; otherwise the widget goes to the right too.
/// </summary>
public enum WidgetAnchor { Left, Clock, Custom }

/// <summary>Everything the app remembers. Serialized as one JSON file.</summary>
public sealed class AppData
{
    public Settings Settings { get; set; } = new();
    public Session Session { get; set; } = new();

    /// <summary>Finished focus sessions per local day, keyed yyyy-MM-dd.</summary>
    public Dictionary<string, DayTotal> Days { get; set; } = [];
}

public sealed class Settings
{
    public const int MaxFocusMinutes = 180, MaxBreakMinutes = 60, MaxSessions = 12, MaxVolume = 100;

    public int FocusMinutes { get; set; } = 25;
    public int ShortBreakMinutes { get; set; } = 5;
    public int LongBreakMinutes { get; set; } = 15;
    public int SessionsPerLongBreak { get; set; } = 4;
    public bool AutoStartBreaks { get; set; }
    public bool AutoStartFocus { get; set; }
    public AlarmSound Alarm { get; set; }

    /// <summary>The user's own sound file, played when Alarm is Own.</summary>
    public string? OwnSound { get; set; }

    /// <summary>0 turns the alarm off.</summary>
    public int Volume { get; set; } = 80;

    /// <summary>One of the codes in <see cref="Strings"/>, or null to follow Windows.</summary>
    public string? Language { get; set; }

    /// <summary>Null until the user picks a spot, which works like Left.</summary>
    public WidgetAnchor? Anchor { get; set; }

    /// <summary>Distance from the taskbar's left edge in DIPs, used when Anchor is Custom.</summary>
    public double CustomOffset { get; set; }

    public int MinutesFor(Phase phase) => phase switch
    {
        Phase.Focus => FocusMinutes,
        Phase.ShortBreak => ShortBreakMinutes,
        _ => LongBreakMinutes,
    };

    /// <summary>Forces hand-edited values back into the range the UI allows.</summary>
    public void Clamp()
    {
        FocusMinutes = Math.Clamp(FocusMinutes, 1, MaxFocusMinutes);
        ShortBreakMinutes = Math.Clamp(ShortBreakMinutes, 1, MaxBreakMinutes);
        LongBreakMinutes = Math.Clamp(LongBreakMinutes, 1, MaxBreakMinutes);
        SessionsPerLongBreak = Math.Clamp(SessionsPerLongBreak, 1, MaxSessions);
        Volume = Math.Clamp(Volume, 0, MaxVolume);
    }
}

/// <summary>The phase in progress, so quitting or rebooting does not lose it.</summary>
public sealed class Session
{
    public Phase Phase { get; set; }
    public bool Started { get; set; }
    public double TotalSeconds { get; set; }
    public double RemainingSeconds { get; set; }

    /// <summary>Focus sessions finished since the last long break.</summary>
    public int FocusDone { get; set; }

    /// <summary>The local day this belongs to, as yyyy-MM-dd. A new day starts over.</summary>
    public string? Day { get; set; }
}

public sealed class DayTotal
{
    public int Sessions { get; set; }
    public double Minutes { get; set; }
}
