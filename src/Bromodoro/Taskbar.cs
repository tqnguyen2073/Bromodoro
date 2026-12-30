using System.Runtime.InteropServices;

namespace Bromodoro;

/// <summary>Where the main Windows taskbar is right now, in physical pixels.</summary>
/// <param name="ClockLeft">Left edge of the notification area (tray icons and clock).</param>
/// <param name="Visible">False while auto-hidden or underneath a full-screen app.</param>
public sealed record TaskbarState(Taskbar.Rect Bounds, Taskbar.Rect Monitor, int ClockLeft, bool Visible);

/// <summary>Win32 calls for finding the taskbar and keeping a window on top of it.</summary>
public static class Taskbar
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Rect
    {
        public int Left, Top, Right, Bottom;
        public readonly int Width => Right - Left;
        public readonly int Height => Bottom - Top;
        public readonly bool Covers(Rect o) => Left <= o.Left && Top <= o.Top && Right >= o.Right && Bottom >= o.Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Point { public int X, Y; }

    // Start, search, task view and Alt+Tab span the whole monitor but are not full-screen apps.
    private static readonly HashSet<string> ShellClasses =
        ["Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow", "Progman", "WorkerW"];

    /// <summary>Null while Explorer is restarting and there is no taskbar.</summary>
    public static TaskbarState? Read(nint widget)
    {
        nint bar = FindWindowExW(0, 0, "Shell_TrayWnd", null);
        if (bar == 0 || !GetWindowRect(bar, out Rect bounds)) return null;

        MonitorInfo info = new() { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfoW(MonitorFromWindow(bar, MonitorDefaultToNearest), ref info)) return null;
        Rect monitor = info.Monitor;

        nint tray = FindWindowExW(bar, 0, "TrayNotifyWnd", null);
        int clockLeft = tray != 0 && GetWindowRect(tray, out Rect t) && t.Width > 0 ? t.Left : bounds.Right;

        // An auto-hidden taskbar slides off its monitor, leaving a sliver of a few pixels.
        int onScreen = Math.Min(bounds.Bottom, monitor.Bottom) - Math.Max(bounds.Top, monitor.Top);
        bool covered = IsCovered(bar, monitor, widget);

        return new TaskbarState(bounds, monitor, clockLeft,
            Visible: IsWindowVisible(bar) && onScreen > bounds.Height / 2 && !covered);
    }

    /// <summary>
    /// Windows drops the taskbar beneath full-screen apps, so look for a window that is both
    /// above it and as big as the monitor.
    /// </summary>
    private static bool IsCovered(nint bar, Rect monitor, nint widget)
    {
        for (nint h = GetWindow(bar, GwHwndPrev); h != 0; h = GetWindow(h, GwHwndPrev))
        {
            if (h == widget || !IsWindowVisible(h)) continue;
            if (!GetWindowRect(h, out Rect r) || !r.Covers(monitor)) continue;
            // Click-through and tool windows are overlays (screen recorders, dimmers), not apps.
            if ((GetWindowLongW(h, GwlExStyle) & (WsExTransparent | WsExToolWindow | WsExNoActivate)) != 0) continue;
            if (DwmGetWindowAttribute(h, DwmwaCloaked, out int cloaked, sizeof(int)) == 0 && cloaked != 0) continue;
            if (ShellClasses.Contains(ClassName(h))) continue;
            return true;
        }
        return false;
    }

    private static bool IsAbove(nint bar, nint widget)
    {
        for (nint h = GetWindow(widget, GwHwndPrev); h != 0; h = GetWindow(h, GwHwndPrev))
            if (h == bar) return true;
        return false;
    }

    private static string ClassName(nint window)
    {
        char[] buffer = new char[256];
        return new string(buffer, 0, GetClassNameW(window, buffer, buffer.Length));
    }

    /// <summary>Keeps clicks on the window from stealing focus, and keeps it out of Alt+Tab.</summary>
    public static void MakeUnobtrusive(nint window) =>
        SetWindowLongW(window, GwlExStyle, GetWindowLongW(window, GwlExStyle) | WsExNoActivate | WsExToolWindow);

    public static void Move(nint window, int x, int y) =>
        SetWindowPos(window, 0, x, y, 0, 0, SwpNoSize | SwpNoZOrder | SwpNoActivate);

    /// <summary>Puts the widget back on top if the taskbar was raised over it.</summary>
    public static void KeepAbove(nint widget)
    {
        nint bar = FindWindowExW(0, 0, "Shell_TrayWnd", null);
        if (bar != 0 && IsAbove(bar, widget))
            SetWindowPos(widget, HwndTopmost, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate);
    }

    public static Rect BoundsOf(nint window) => GetWindowRect(window, out Rect r) ? r : default;

    public static Point Cursor => GetCursorPos(out Point p) ? p : default;

    /// <summary>Calls back whenever another window comes to the front. Keep the delegate alive.</summary>
    public static nint WatchForeground(WinEventProc callback) =>
        SetWinEventHook(EventSystemForeground, EventSystemForeground, 0, callback, 0, 0, 0);

    /// <summary>
    /// Calls back whenever windows change order, with <see cref="Desktop"/> as the window when they
    /// are top-level ones. Keep the delegate alive.
    /// </summary>
    public static nint WatchReorder(WinEventProc callback) =>
        SetWinEventHook(EventObjectReorder, EventObjectReorder, 0, callback, 0, 0, 0);

    public static nint Desktop { get; } = GetDesktopWindow();

    public static void StopWatching(nint hook) => UnhookWinEvent(hook);

    public delegate void WinEventProc(nint hook, uint ev, nint window, int obj, int child, uint thread, uint time);

    private const uint GwHwndPrev = 3, MonitorDefaultToNearest = 2, EventSystemForeground = 3, EventObjectReorder = 0x8004;
    private const uint SwpNoSize = 1, SwpNoMove = 2, SwpNoZOrder = 4, SwpNoActivate = 0x10;
    private const int GwlExStyle = -20, WsExTransparent = 0x20, WsExToolWindow = 0x80, WsExNoActivate = 0x08000000;
    private const int DwmwaCloaked = 14;
    private const nint HwndTopmost = -1;

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo { public int Size; public Rect Monitor, Work; public uint Flags; }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint FindWindowExW(nint parent, nint after, string className, string? title);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint window, out Rect rect);
    [DllImport("user32.dll")] private static extern nint MonitorFromWindow(nint window, uint flags);
    [DllImport("user32.dll")] private static extern bool GetMonitorInfoW(nint monitor, ref MonitorInfo info);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll")] private static extern nint GetWindow(nint window, uint command);
    [DllImport("user32.dll")] private static extern int GetWindowLongW(nint window, int index);
    [DllImport("user32.dll")] private static extern int SetWindowLongW(nint window, int index, int value);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassNameW(nint window, [Out] char[] name, int length);
    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out Point point);
    [DllImport("user32.dll")]
    private static extern nint SetWinEventHook(uint min, uint max, nint module, WinEventProc proc, uint process, uint thread, uint flags);
    [DllImport("user32.dll")] private static extern nint GetDesktopWindow();
    [DllImport("user32.dll")] private static extern bool UnhookWinEvent(nint hook);
    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(nint window, int attribute, out int value, int size);
}
