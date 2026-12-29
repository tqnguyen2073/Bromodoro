using System.Windows;
using System.Windows.Media;

namespace Bromodoro;

/// <summary>
/// The taskbar widget follows the light or dark taskbar. The tomato has its own colors: ripe red
/// for focus, unripe green for breaks.
/// </summary>
public static class Theme
{
    public static void Apply(Phase phase)
    {
        bool light = WindowsSettings.TaskbarIsLight;
        bool focus = phase == Phase.Focus;

        Set("Text", light ? "#1B1B1B" : "#FFFFFF");
        Set("TextMuted", light ? "#5A5A5A" : "#C8C8C8");
        Set("Hover", light ? "#12000000" : "#17FFFFFF");
        Set("Pressed", light ? "#20000000" : "#26FFFFFF");
        Set("TaskbarHover", light ? "#A0FFFFFF" : "#17FFFFFF");
        Set("Track", light ? "#26000000" : "#30FFFFFF");
        Set("OnAccent", light ? "#FFFFFF" : "#1B1B1B");
        Set("Accent", focus ? (light ? "#C23A2B" : "#FF8373") : (light ? "#1B7556" : "#62CDA5"));
        Set("Leaf", light ? "#2F8A3F" : "#6CCB6A");

        SetRadial("Skin", focus ? "#C22A18" : "#2B8A4B", focus ? "#F0503A" : "#6CCB74", 0.93);
        SetRadial("Flesh", focus ? "#4A0E09" : "#0B2B1A", focus ? "#A62A1C" : "#22703F", 0.45);
        Set("Fiber", focus ? "#24FFB09A" : "#24B8FFC8");
        Set("Channel", focus ? "#240604" : "#04170D");
        Set("Light", focus ? "#FF6A4D" : "#5FEA9F");
        Set("LightOff", focus ? "#33FF8A70" : "#335FEA9F");
        Set("OnLight", focus ? "#2A0705" : "#04170D");
        Set("Core", focus ? "#1C0504" : "#04150C");
        Set("CoreEdge", focus ? "#66FF6A4D" : "#665FEA9F");
        Set("PlateText", "#FFFFFF");
        Set("PlateMuted", focus ? "#FFC9BC" : "#BFEBCF");
        Set("ChamberFill", focus ? "#8C2A0805" : "#8C05180E");
        Set("ChamberEdge", focus ? "#59FF9C86" : "#5996F0B5");
        Set("ChamberHover", "#26FFFFFF");
        Set("SeedEmpty", "#38FFFFFF");
        Set("OnJelly", "#3A1503");
        Set("Jelly", "#FFBE4D");
    }

    /// <summary>Latin text stays in the Windows 11 font; the language's own font fills in the rest.</summary>
    public static void ApplyFont(string languageFont)
    {
        Application.Current.Resources["UiFont"] = new FontFamily($"Segoe UI Variable Text, Segoe UI, {languageFont}");
        Application.Current.Resources["DisplayFont"] = new FontFamily($"Segoe UI Variable Display, Segoe UI, {languageFont}");
    }

    private static void Set(string key, string color) => Add(key, new SolidColorBrush(Parse(color)));

    private static void SetRadial(string key, string center, string edge, double solidUntil) =>
        Add(key, new RadialGradientBrush(
            [new GradientStop(Parse(center), solidUntil), new GradientStop(Parse(edge), 1)]));

    private static Color Parse(string color) => (Color)ColorConverter.ConvertFromString(color);

    private static void Add(string key, Brush brush)
    {
        brush.Freeze();
        Application.Current.Resources[key] = brush;
    }
}
