using System.Runtime.InteropServices;
namespace MiliDesk.Windows;

public static partial class Native
{
    [DllImport("user32.dll")] static extern int GetWindowLongW(nint hwnd, int index);
    [DllImport("user32.dll")] static extern int SetWindowLongW(nint hwnd, int index, int style);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int w, int h, int flags);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Point xy);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(nint window);
    [StructLayout(LayoutKind.Sequential)] public struct Point { public int X, Y; }
    [DllImport("user32.dll")] public static extern nint WindowFromPoint(Point p);
    [DllImport("user32.dll")] public static extern nint GetForegroundWindow();
    public static Point Cursor { get { GetCursorPos(out var p); return p; } }
    public static void Pass(nint hwnd, bool pass)
    {
        int style = GetWindowLongW(hwnd, -20) | 0x08000080;
        SetWindowLongW(hwnd, -20, pass ? style | 32 : style & ~32);
    }
    public static void Position(nint hwnd, int x, int y, int w, int h) => SetWindowPos(hwnd, 0, x, y, w, h, 20);
    public static void Place(nint hwnd, int x, int y, int size) => SetWindowPos(hwnd, 0, x, y, size, size, 20);
}


