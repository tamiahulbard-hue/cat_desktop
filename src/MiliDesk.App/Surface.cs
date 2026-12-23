using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
namespace MiliDesk.App;

// Windows expects premultiplied BGRA. Keep a single top-down DIB selected per window.
internal sealed class Surface : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    struct Header { public int Size, Width, Height; public ushort Planes, Depth; public int Compression, Bytes, X, Y, Used, Important; }
    [StructLayout(LayoutKind.Sequential)]
    struct Blend { public byte Op, Flags, Alpha, Format; }
    [DllImport("gdi32.dll")] static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32.dll")] static extern nint CreateDIBSection(nint dc, ref Header info, int mode, out nint ptr, nint file, int offset);
    [DllImport("gdi32.dll")] static extern nint SelectObject(nint dc, nint obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(nint obj);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(nint dc);
    [DllImport("user32.dll", SetLastError = true)] static extern bool UpdateLayeredWindow(nint hwnd, nint dst, ref Point pos, ref Size size, nint src, ref Point origin, int key, ref Blend blend, int flags);
    nint dc, dib, previous;
    Bitmap? buffer;
    public void Draw(nint handle, Point at, int side, Bitmap sprite, bool left, int angle, float x, float y)
    {
        if (buffer?.Width != side)
        {
            Dispose();
            dc = CreateCompatibleDC(0);
            Header header = new() { Size = 40, Width = side, Height = -side, Planes = 1, Depth = 32 };
            dib = CreateDIBSection(dc, ref header, 0, out var pixels, 0, 0);
            if (dib == 0 || dc == 0) throw new InvalidOperationException("无法分配绘图缓冲区");
            previous = SelectObject(dc, dib);
            buffer = new(side, side, side * 4, PixelFormat.Format32bppPArgb, pixels);
        }
        using (var g = Graphics.FromImage(buffer))
        {
            g.CompositingMode = CompositingMode.SourceCopy;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.Clear(Color.Transparent);
            if (angle != 0) { g.TranslateTransform(x, y); g.RotateTransform(angle); g.TranslateTransform(-x, -y); }
            if (left) { g.TranslateTransform(side, 0); g.ScaleTransform(-1, 1); }
            g.DrawImage(sprite, new Rectangle(0, 0, side, side), 0, 0, 96, 96, GraphicsUnit.Pixel);
        }
        Point origin = new(); Size size = new(side, side); Blend blend = new() { Alpha = 255, Format = 1 };
        if (!UpdateLayeredWindow(handle, 0, ref at, ref size, dc, ref origin, 0, ref blend, 2))
            throw new System.ComponentModel.Win32Exception();
    }
    internal bool CheckAlpha() => buffer != null && buffer.GetPixel(1, 1).A == 0 && buffer.GetPixel(buffer.Width / 2, buffer.Height / 2).A > 0;
    public void Dispose()
    {
        buffer?.Dispose(); buffer = null;
        if (previous != 0) SelectObject(dc, previous);
        if (dib != 0) DeleteObject(dib);
        if (dc != 0) DeleteDC(dc);
        dc = dib = previous = 0;
    }
}
