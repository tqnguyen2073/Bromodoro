using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Bromodoro;

/// <summary>
/// Makes the taskbar leave real room for the widget. Windows has no API for that, but it does move
/// everything over for tray icons, so this adds a row of blank ones for the widget to sit on.
/// </summary>
public sealed class TraySlot(nint window) : IDisposable
{
    private const int Icons = 4; // 32 DIPs each, just wider than the widget
    private const int MaxTries = 12;
    private const string SettingsKey = @"Control Panel\NotifyIconSettings";

    private nint _blank;
    private bool _added;
    private int _tries;
    private long _nextTry;

    /// <summary>Windows would not put the icons side by side on the taskbar.</summary>
    public bool Failed => _tries >= MaxTries;

    /// <summary>
    /// The room reserved, or null while the taskbar is still making it. Call repeatedly: this also
    /// brings the icons back after Explorer restarts.
    /// </summary>
    public Taskbar.Rect? Reserve()
    {
        if (!_added)
        {
            if (Environment.TickCount64 < _nextTry) return null;
            _nextTry = Environment.TickCount64 + 1000;
            _added = AddIcons();
            if (!_added) return null;
        }

        Taskbar.Rect[] rects = new Taskbar.Rect[Icons];
        for (int i = 0; i < Icons; i++)
        {
            IconId id = new() { Size = Marshal.SizeOf<IconId>(), Window = window, Id = (uint)i + 1 };
            if (Shell_NotifyIconGetRect(ref id, out rects[i]) != 0)
            {
                RemoveIcons(); // half gone after an Explorer restart: start over
                return null;
            }
        }

        if (Span(rects) is { } room)
        {
            _tries = 0;
            return room;
        }

        // New icons start in the overflow menu; this is the switch in Settings that shows them.
        if (!Failed && Environment.TickCount64 >= _nextTry)
        {
            _tries++;
            _nextTry = Environment.TickCount64 + 500;
            ShowOnTaskbar();
        }
        return null;
    }

    public void Release()
    {
        if (_added) RemoveIcons();
        _tries = 0;
        _nextTry = 0;
    }

    public void Dispose()
    {
        Release();
        if (_blank != 0) DestroyIcon(_blank);
        _blank = 0;
    }

    /// <summary>The area covered by icons standing side by side, or null if they are not.</summary>
    public static Taskbar.Rect? Span(IEnumerable<Taskbar.Rect> icons)
    {
        Taskbar.Rect[] row = [.. icons.OrderBy(r => r.Left)];
        for (int i = 1; i < row.Length; i++)
            if (row[i].Width <= 0 || row[i].Top != row[0].Top || Math.Abs(row[i].Left - row[i - 1].Right) > 2) return null;
        return new Taskbar.Rect { Left = row[0].Left, Top = row[0].Top, Right = row[^1].Right, Bottom = row[0].Bottom };
    }

    private bool AddIcons()
    {
        if (_blank == 0)
        {
            byte[] keepBackground = new byte[32], black = new byte[32];
            Array.Fill(keepBackground, (byte)0xFF);
            _blank = CreateIcon(0, 16, 16, 1, 1, keepBackground, black);
        }
        for (uint id = 1; id <= Icons; id++)
        {
            IconData data = Data(id);
            if (Shell_NotifyIconW(NimAdd, ref data)) continue;
            RemoveIcons();
            return false;
        }
        return true;
    }

    private void RemoveIcons()
    {
        for (uint id = 1; id <= Icons; id++)
        {
            IconData data = Data(id);
            Shell_NotifyIconW(NimDelete, ref data);
        }
        _added = false;
    }

    private IconData Data(uint id) => new()
    {
        Size = Marshal.SizeOf<IconData>(), Window = window, Id = id, Flags = NifIcon | NifTip,
        Icon = _blank, Tip = "Bromodoro", Info = "", InfoTitle = "",
    };

    private static void ShowOnTaskbar()
    {
        using RegistryKey? all = Registry.CurrentUser.OpenSubKey(SettingsKey);
        foreach (string name in all?.GetSubKeyNames() ?? [])
        {
            using RegistryKey? icon = Registry.CurrentUser.OpenSubKey($@"{SettingsKey}\{name}", writable: true);
            if (icon?.GetValue("ExecutablePath") is string path &&
                string.Equals(path, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase))
                icon.SetValue("IsPromoted", 1, RegistryValueKind.DWord);
        }
    }

    private const uint NimAdd = 0, NimDelete = 2, NifIcon = 2, NifTip = 4;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct IconData
    {
        public int Size;
        public nint Window;
        public uint Id, Flags, CallbackMessage;
        public nint Icon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Tip;
        public uint State, StateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Info;
        public uint Version;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string InfoTitle;
        public uint InfoFlags;
        public Guid Guid;
        public nint BalloonIcon;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IconId { public int Size; public nint Window; public uint Id; public Guid Guid; }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Shell_NotifyIconW(uint message, ref IconData data);
    [DllImport("shell32.dll")]
    private static extern int Shell_NotifyIconGetRect(ref IconId id, out Taskbar.Rect rect);
    [DllImport("user32.dll")]
    private static extern nint CreateIcon(nint instance, int width, int height, byte planes, byte bits, byte[] and, byte[] xor);
    [DllImport("user32.dll")] private static extern bool DestroyIcon(nint icon);
}
