using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MiliDesk.Core;
using MiliDesk.Infrastructure;
namespace MiliDesk.App;

public sealed partial class Pet
{
    static Cell ReferencePhoto(string path)
    {
        if (new Uri(path).IsUnc) throw new InvalidDataException();
        var data = ReadBytes(path);
        var (width, height) = LocalPicture.Measure(data);
        using var stream = new MemoryStream(data, false);
        var frame = BitmapFrame.Create(stream, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnDemand);
        if (frame.PixelWidth != width || frame.PixelHeight != height) throw new InvalidDataException();
        int rotation = 1;
        if (frame.Metadata is BitmapMetadata tags)
        {
            foreach (var query in new[] { "/app1/ifd/{ushort=274}", "/eXIf/ifd/{ushort=274}" })
                try { if (tags.GetQuery(query) is ushort n && n is > 0 and <= 8) { rotation = n; break; } }
                catch (Exception e) when (e is NotSupportedException or ArgumentException or System.Runtime.InteropServices.COMException) { }
        }
        double k = Math.Min(1d, 600d / Math.Max(width, height));
        BitmapSource limited = k == 1 ? frame : new TransformedBitmap(frame, new ScaleTransform(k, k));
        width = limited.PixelWidth; height = limited.PixelHeight;
        Cell original = new(width, height); original.Load(limited);
        var result = rotation < 5 ? new Cell(width, height) : new Cell(height, width);
        for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
        {
            var (u, v) = LocalPicture.Turn(x, y, width, height, rotation);
            result.Pixels[v * result.W + u] = original.Pixels[y * width + x];
        }
        return result;
    }
    void PickColors(Window owner, Action<int[]> accept)
    {
        var open = new Microsoft.Win32.OpenFileDialog { Filter = "PNG, JPEG|*.png;*.jpg;*.jpeg", AddToRecent = false };
        if (open.ShowDialog(owner) != true) return;
        var image = ReferencePhoto(open.FileName);
        var p = new StackPanel { Margin = new(12) };
        var w = Sheet(english ? "Pick coat colors" : "框选毛色", p, 660); w.Owner = owner;
        Label(p, english ? "Drag a rectangle over the coat, then choose Use." : "在毛色区域拖出选框，点击使用色板。透明处会跳过。");
        var layer = Add(p, new Canvas { Width = image.W, Height = image.H, Background = Ink });
        Add(layer, new Image { Source = image.Image(), Width = image.W, Height = image.H, Stretch = Stretch.Fill });
        var border = Add(layer, new Border { BorderBrush = Brushes.White, BorderThickness = new(1), Background = Brush("#33FFFFFF") });
        var msg = Label(p, "");
        Point start = default; int[] colors = [];
        layer.MouseLeftButtonDown += (_, e) => { start = e.GetPosition(layer); layer.CaptureMouse(); };
        layer.MouseMove += (_, e) =>
        {
            if (!layer.IsMouseCaptured) return;
            var pos = e.GetPosition(layer);
            var r = new Rect(start, new Point(Math.Clamp(pos.X, 0, image.W), Math.Clamp(pos.Y, 0, image.H)));
            Canvas.SetLeft(border, r.Left); Canvas.SetTop(border, r.Top); border.Width = r.Width; border.Height = r.Height;
        };
        layer.MouseLeftButtonUp += (_, _) =>
        {
            layer.ReleaseMouseCapture();
            if (double.IsNaN(border.Width)) return;
            int l = (int)Canvas.GetLeft(border), t = (int)Canvas.GetTop(border);
            colors = LocalPicture.Swatches(Enumerable.Range(t, (int)border.Height).SelectMany(y => image.Pixels.Skip(y * image.W + l).Take((int)border.Width)));
            msg.Text = colors.Length == 0 ? (english ? "Select some opaque pixels." : "请框选有颜色的区域。") : string.Join("   ", colors.Select(c => $"#{c:X6}"));
        };
        Btn(p, english ? "Use colors" : "使用色板", () => { if (colors.Length > 0) { accept(colors); w.Close(); } }, true);
        w.ShowDialog();
    }
    static Cell PoseCell(Coat coat, string action, int frame)
    {
        var (pixels, head) = coat.Draw(action, frame);
        return new(96, 96) { Pixels = pixels, Head = head, Ms = action == "sleep" ? 360 : 130 };
    }
    byte[] MakeCoat(Coat coat, string name)
    {
        var book = new Sketchbook();
        foreach (var action in Coat.Clips)
        {
            book.Layers[action] = Enumerable.Range(0, 8).Select(i => PoseCell(coat, action, i)).ToList();
            if (actions[action].Loop) book.Loops.Add(action);
        }
        return book.Export(new PackInfo(1, name, null, null, null, null, null), actions);
    }
    int AdoptDesign(int kind, string name, byte[] data)
    {
        var f = prefs.Family;
        if (name.Trim().Length is < 1 or > 12) throw new InvalidDataException();
        int id = f.AdoptAnother(kind, name, DateOnly.FromDateTime(DateTime.Today), plan.Rounds) ?? throw new InvalidDataException();
        var target = SkinPath(id); var temp = target + ".tmp";
        try { File.WriteAllBytes(temp, data); File.Move(temp, target); }
        catch { f.Species.Remove(id); f.Others.Remove(id); throw; }
        Save(); return id;
    }
    void Designer()
    {
        var p = new StackPanel { Margin = new(16) }; var w = Sheet(english ? "Make a companion" : "专属伙伴", p, 545); w.Owner = panel;
        Label(p, english ? "Start by hand, or choose your own PNG or JPEG to sample colors. Only pixels you create enter the pack. No upload." : "可纯手工制作，或选择有使用权的本地 PNG、JPEG 框选取色。上限 12 MiB、1600 万像素。原图不上传、不存入作品，取色不自动还原外貌。");
        var top = Row(p);
        var name = Field(top, english ? "Cocoa" : "可可"); name.MaxLength = 12; name.Width = 140;
        var view = Add(top, new ComboBox { ItemsSource = Coat.Clips, SelectedIndex = 0 });
        var art = Add(p, new Image { Width = 200, Height = 200, RenderTransformOrigin = new(.5, .5) });
        RenderOptions.SetBitmapScalingMode(art, BitmapScalingMode.NearestNeighbor);
        var row = Row(p); var colors = Row(p);
        var coat = new Coat(); var undo = new Stack<Coat>();
        var index = 0;
        var status = Label(p, "");
        void Preview() { art.Source = PoseCell(coat, (string)view.SelectedItem, index).Image(); }
        void Change(Coat c) { undo.Push(coat); coat = c; Preview(); }
        Btn(row, english ? "Cat" : "猫", () => Change(coat with { Dog = false }));
        Btn(row, english ? "Dog" : "狗", () => Change(coat with { Dog = true }));
        Btn(row, english ? "Ears" : "耳型", () => Change(coat with { Ear = (coat.Ear + 1) % 3 }));
        Btn(row, english ? "Pattern" : "花纹", () => Change(coat with { Pattern = (coat.Pattern + 1) % 3 }));
        Btn(row, english ? "Spots" : "斑点", () => Change(coat with { Spots = (coat.Spots + 1) % 6 }));
        Btn(row, english ? "Length" : "尾长", () => Change(coat with { Tail = coat.Tail >= 24 ? 4 : coat.Tail + 4 }));
        Btn(row, english ? "Build" : "身形", () => Change(coat with { Size = coat.Size >= 4 ? -4 : coat.Size + 2 }));
        Btn(row, english ? "Flip" : "转身", () => art.RenderTransform = new ScaleTransform(art.RenderTransform.Value.M11 < 0 ? 1 : -1, 1));
        Btn(row, english ? "Frame" : "下一帧", () => { index = (index + 1) % 8; Preview(); });
        Btn(row, english ? "Undo" : "撤销", () => { if (undo.TryPop(out var old)) { coat = old; Preview(); } });
        Btn(row, english ? "Reset" : "重置", () => Change(new()));
        var part = Add(colors, new ComboBox { ItemsSource = english ? new[] { "Fur", "Pattern", "Eyes", "Collar" } : new[] { "毛色", "花纹", "眼睛", "项圈" }, SelectedIndex = 0 });
        var hex = Field(colors, "E5656B"); hex.MaxLength = 6;
        void Colorize(int c) { hex.Text = $"{c:X6}"; Change(part.SelectedIndex switch { 0 => coat with { Fur = c }, 1 => coat with { Patch = c }, 2 => coat with { Eye = c }, _ => coat with { Collar = c } }); }
        Btn(colors, english ? "Apply hex" : "应用色号", () => { if (hex.Text.Length == 6 && int.TryParse(hex.Text, System.Globalization.NumberStyles.HexNumber, null, out int c)) Colorize(c); });
        Btn(colors, english ? "Remove collar" : "摘下项圈", () => Change(coat with { Collar = -1 }));
        var swatches = Row(p);
        void Palette(int[] values)
        {
            swatches.Children.Clear();
            foreach (var c in values) { var btn = Btn(swatches, "   ", () => Colorize(c)); btn.Background = Brush($"#{c:X6}"); btn.ToolTip = $"#{c:X6}"; }
        }
        Palette([0x412E42, 0xF8EFCF, 0xA15948, 0xFAAD74, 0x4EA591, 0x6397BE]);
        Btn(p, english ? "Choose local image" : "从本地图片取色", () =>
        {
            try { PickColors(w, Palette); } catch { status.Text = english ? "Could not read photo. Check size and format." : "无法读取，请检查图片格式与大小。"; }
        });
        var files = Row(p);
        void Create(int mode)
        {
            try
            {
                string text = name.Text.Trim();
                var bytes = MakeCoat(coat, text); var custom = ReadPack(bytes);
                string info = english ? $"{text} · {Coat.Clips.Length} poses · {bytes.Length / 1024} KiB · format 1 · missing poses use idle" : $"{text} · {Coat.Clips.Length} 组动作 · {bytes.Length / 1024} KiB · 格式 1 · 缺失动作回退至 idle";
                if (MessageBox.Show(w, info, "MiliDesk", MessageBoxButton.OKCancel) != MessageBoxResult.OK) return;
                if (mode == 0)
                {
                    var save = new Microsoft.Win32.SaveFileDialog { Filter = "MiliDesk|*.milipack", DefaultExt = ".milipack", FileName = "Companion.milipack" };
                    if (save.ShowDialog(w) != true || new Uri(save.FileName).IsUnc || !save.FileName.EndsWith(".milipack", StringComparison.OrdinalIgnoreCase)) return;
                    var tmp = save.FileName + Guid.NewGuid() + ".tmp";
                    try { File.WriteAllBytes(tmp, bytes); File.Move(tmp, save.FileName, true); } finally { if (File.Exists(tmp)) File.Delete(tmp); }
                }
                else if (mode == 1) ApplySkin(custom, bytes);
                else AdoptDesign(coat.Dog ? 3 : 0, text, bytes);
                status.Text = mode == 2 ? (english ? "Adopted. Choose the pet in Family." : "已领养，可在伙伴家庭切换。") : (english ? "Saved" : "已保存");
            }
            catch { status.Text = english ? "Check name and file access." : "操作失败，请检查名字和文件权限。"; }
        }
        Btn(files, english ? "Export" : "另存作品", () => Create(0));
        Btn(files, english ? "Apply look" : "替换当前外观", () => Create(1));
        Btn(files, english ? "Adopt" : "领养新伙伴", () => Create(2), true);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(130) };
        timer.Tick += (_, _) => { index = (index + 1) % 8; Preview(); }; w.Closed += (_, _) => timer.Stop();
        view.SelectionChanged += (_, _) => Preview();
        Preview(); if (!prefs.Still) timer.Start();
        if (smoke) w.Loaded += (_, _) => w.Close(); w.ShowDialog();
    }
}
