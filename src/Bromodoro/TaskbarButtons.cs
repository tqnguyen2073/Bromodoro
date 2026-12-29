using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;

namespace Bromodoro;

/// <summary>Finds the empty stretch of taskbar to the left of the Start button.</summary>
public static class TaskbarButtons
{
    /// <summary>
    /// Physical pixels, or null if there is none. Asks Explorer, so call it off the UI thread.
    /// </summary>
    public static (int Left, int Right)? FreeZone()
    {
        try
        {
            AutomationElement? bar = AutomationElement.RootElement.FindFirst(TreeScope.Children,
                new PropertyCondition(AutomationElement.ClassNameProperty, "Shell_TrayWnd"));
            AutomationElement? frame = bar?.FindFirst(TreeScope.Descendants,
                new PropertyCondition(AutomationElement.AutomationIdProperty, "TaskbarFrame"));
            if (bar is null || frame is null) return null;

            Rect? start = null;
            List<Rect> buttons = [];
            foreach (AutomationElement child in frame.FindAll(TreeScope.Children, System.Windows.Automation.Condition.TrueCondition))
            {
                Rect r = child.Current.BoundingRectangle;
                if (r.IsEmpty || r.Width <= 0) continue;
                if (child.Current.AutomationId == "StartButton") start = r;
                buttons.Add(r);
            }
            if (start is not { } s) return null;

            // The Widgets button (weather) sits at the far left when icons are centered.
            double left = buttons.Where(b => b.Right <= s.Left).Select(b => b.Right)
                .Append(bar.Current.BoundingRectangle.Left).Max();
            return ((int)left, (int)s.Left);
        }
        catch (Exception e) when (e is ElementNotAvailableException or COMException or TimeoutException or InvalidOperationException)
        {
            return null; // Explorer is restarting or busy
        }
    }
}
