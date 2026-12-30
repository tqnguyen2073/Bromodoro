namespace Bromodoro;

/// <summary>Wording shared by the widget and the panel.</summary>
public static class Display
{
    public const string PlayGlyph = "\uF5B0", PauseGlyph = "\uF8AE", ResetGlyph = "\uE72C", StartOverGlyph = "\uE892";

    public static string Time(TimeSpan t)
    {
        int seconds = (int)Math.Ceiling(t.TotalSeconds);
        return $"{seconds / 60:00}:{seconds % 60:00}";
    }

    public static string Name(Phase phase) => phase switch
    {
        Phase.Focus => Strings.Current.Focus,
        Phase.ShortBreak => Strings.Current.ShortBreak,
        _ => Strings.Current.LongBreak,
    };

    public static string Minutes(double minutes)
    {
        int total = (int)Math.Round(minutes);
        return total < 60 ? string.Format(Strings.Current.Minutes, total)
            : total % 60 == 0 ? string.Format(Strings.Current.Hours, total / 60)
            : string.Format(Strings.Current.HoursMinutes, total / 60, total % 60);
    }
}
