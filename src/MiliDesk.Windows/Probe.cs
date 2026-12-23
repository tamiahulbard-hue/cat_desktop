using System.Runtime.InteropServices;
using MiliDesk.Core;
namespace MiliDesk.Windows;

public sealed class Probe : IDesktopProbe
{
    [StructLayout(LayoutKind.Sequential)] struct Box { public int L, T, R, B; public RectI Value => new(L, T, R, B); }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Info
    {
        public int Size; public Box Bounds, Work; public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Device;
    }
    [StructLayout(LayoutKind.Sequential)] struct Last { public uint Size, Tick; }
    delegate bool EnumProc(nint monitor, nint dc, nint area, nint data);
    [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(nint dc, nint rect, EnumProc proc, nint data);
    [DllImport("user32.dll")] static extern nint MonitorFromPoint(Native.Point p, int flags);
    [DllImport("user32.dll")] static extern bool GetMonitorInfoW(nint m, ref Info info);
    [DllImport("shcore.dll")] static extern int GetDpiForMonitor(nint monitor, int type, out uint x, out uint y);
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref Last info);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] static extern bool IsZoomed(nint hwnd);
    [DllImport("user32.dll")] static extern nint GetShellWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint hwnd, out int pid);
    [DllImport("user32.dll")] static extern int GetWindowLongW(nint hwnd, int index);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint hwnd, int attr, out Box b, int size);
    [DllImport("wtsapi32.dll")] static extern bool WTSQuerySessionInformationW(nint server, int session, int info, out nint buffer, out int length);
    [DllImport("wtsapi32.dll")] static extern void WTSFreeMemory(nint buffer);
    // WTSINFOEXW level 1 on x64. The aligned data union begins at byte 8.
    public static bool SessionLocked()
    {
        if (!WTSQuerySessionInformationW(0, -1, 25, out var data, out int length)) return false;
        try { return length >= 20 && Marshal.ReadInt32(data) == 1 && Marshal.ReadInt32(data, 16) == 0; }
        finally { WTSFreeMemory(data); }
    }
    public volatile bool Locked = SessionLocked();
    public Desktop Sample()
    {
        var p = Native.Cursor;
        var screens = new List<ScreenInfo>();
        nint current = MonitorFromPoint(p, 2);
        EnumDisplayMonitors(0, 0, (m, _, _, _) =>
        {
            Info info = new() { Size = Marshal.SizeOf<Info>() };
            if (GetMonitorInfoW(m, ref info))
            {
                double dpi = GetDpiForMonitor(m, 0, out uint x, out _) == 0 ? x / 96d : 1;
                var screen = new ScreenInfo(info.Bounds.Value, info.Work.Value, dpi, info.Device, (info.Flags & 1) != 0);
                if (m == current) screens.Insert(0, screen); else screens.Add(screen);
            }
            return true;
        }, 0);
        if (screens.Count == 0) screens.Add(new(new(0, 0, 800, 600), new(0, 0, 800, 560), 1, "fallback", true));
        nint h = Native.GetForegroundWindow();
        GetWindowThreadProcessId(h, out int pid);
        Platform? front = null;
        bool full = false;
        if (h != 0 && pid != Environment.ProcessId && h != GetShellWindow() && !IsIconic(h) && IsWindowVisible(h)
            && (GetWindowLongW(h, -20) & 128) == 0 && DwmGetWindowAttribute(h, 9, out var b, 16) == 0)
        {
            full = screens.Any(s => b.L <= s.Bounds.L && b.T <= s.Bounds.T && b.R >= s.Bounds.R && b.B >= s.Bounds.B)
                && (GetWindowLongW(h, -16) & 0xc00000) == 0;
            if (!full && !IsZoomed(h)) front = new(h, b.Value);
        }
        Last last = new() { Size = 8 };
        double idle = GetLastInputInfo(ref last) ? unchecked((uint)Environment.TickCount - last.Tick) / 1000d : 0;
        return new(screens.ToArray(), front, p.X, p.Y, idle, Locked, full);
    }
}
