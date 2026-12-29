namespace Bromodoro;

/// <summary>Wording shared by the widget and the panel.</summary>
public static class Display
{
    public const string PlayGlyph = "\uF5B0", PauseGlyph = "\uF8AE";

    public static string Time(TimeSpan t)
    {
        int seconds = (int)Math.Ceiling(t.TotalSeconds);
        return $"{seconds / 60:00}:{seconds % 60:00}";
    }

    public static string Name(Phase phase) => phase switch
    {
        Phase.Focus => "Focus",
        Phase.ShortBreak => "Short break",
        _ => "Long break",
    };

    public static string Minutes(double minutes)
    {
        int total = (int)Math.Round(minutes);
        return total < 60 ? $"{total} min" : total % 60 == 0 ? $"{total / 60} h" : $"{total / 60} h {total % 60} min";
    }
}
