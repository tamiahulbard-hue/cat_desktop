using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MiliDesk.Infrastructure;
using MiliDesk.Core;

namespace MiliDesk.App;

public sealed partial class Pet
{
    static Sketchbook ImportArt(Skin? source)
    {
        var book = new Sketchbook();
        if (source == null) { book.Loops.Add("idle"); return book; }
        foreach (var (id, clip) in source.Data.Poses)
        {
            if (clip.Loop) book.Loops.Add(id);
            var list = book.Layers[id] = [];
            for (int j = 0; j < clip.Frames.Length; j++)
            {
                var c = new Cell(96, 96) { Head = [.. clip.Heads[j]], Ms = clip.DurationMs[j] };
                c.Load(source.Images[clip.Frames[j]]); list.Add(c);
            }
        }
        if (source.Data.Info.Accessory is { } a) book.Get("wear")[0].Load(source.Images[a]);
        if (source.Data.Info.Furniture is { } f) book.Get("bed")[0].Load(source.Images[f]);
        return book;
    }
    void PixelStudio(Window owner, Skin? source)
    {
        var book = ImportArt(source);
        var root = new StackPanel { Margin = new(14) };
        var w = Sheet(english ? "Pixel Studio" : "像素工作室", root, 815); w.Owner = owner;
        var meta = source?.Data.Info;
        var top = Row(root);
        var name = Field(top, meta?.Name ?? (english ? "My pet" : "我的伙伴")); name.MaxLength = 28; name.Width = 125;
        var select = Add(top, new ComboBox { ItemsSource = actions.Keys.Concat(["wear", "bed"]).ToList(), SelectedIndex = 0, Width = 116 });
        var style = Add(top, new ComboBox { ItemsSource = Models.Personas.Keys.Select(Tr).ToArray(), SelectedIndex = Math.Max(0, Models.Personas.Keys.ToList().IndexOf(meta?.Personality ?? "软萌")), MinWidth = 90 });
        var behavior = Add(top, new ComboBox { ItemsSource = english ? Enum.GetNames<Temper>() : new[] { "黏人", "高冷", "贪吃", "胆小", "调皮", "慵懒" }, SelectedIndex = (int)(meta?.Behavior ?? cat.Temper), MinWidth = 90 });
        var greetingField = Field(root, meta?.Greeting ?? "", english ? "Greeting" : "问候语"); greetingField.MaxLength = 120;
        Label(root, english ? "Left paint · right erase · idle required for pets · wear = accessory · bed = furniture" : "左键画笔，右键擦除。角色须有 idle 动作。wear 画饰品，bed 画家具。画布坐标从 0 开始。");
        var row = Row(root);
        var grid = Add(row, new Grid { Background = Brush("#DAD2CA"), Width = 432, Height = 432 });
        Image Pixel(Panel p) { var im = new Image { Stretch = Stretch.Fill }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.NearestNeighbor); p.Children.Add(im); return im; }
        var ghost = Pixel(grid); ghost.Opacity = .32; var image = Pixel(grid);
        var tools = Add(row, new StackPanel { Width = 277, Margin = new(10) });
        var preview = Pixel(tools); preview.Height = 140; preview.Width = 140;
        var palette = Row(tools); int color = unchecked((int)0xFF513D32);
        var swatch = Label(tools, "#513D32");
        foreach (var hex in "513D32 FFAC58 FFF1C8 FFFFFF 25223C B46547 E2676D F9B1A0 9FCBA3 37766F 66AEDE AD96DC".Split())
        {
            var b = Btn(palette, " ", () => { color = unchecked((int)(0xff000000u | Convert.ToUInt32(hex, 16))); swatch.Text = "#" + hex; });
            b.Width = b.Height = 32; b.Background = Brush("#" + hex); b.ToolTip = hex;
        }
        var edits = Row(tools);
        var onion = Check(tools, english ? "Show previous frame" : "显示前一帧", true, _ => { });
        var loop = Check(tools, english ? "Loop" : "循环", true, _ => { });
        var mark = Label(tools, "");
        var custom = Row(root);
        var rgb = Field(custom, "513D32", english ? "Hex color" : "六位色号"); rgb.MaxLength = 6;
        Btn(custom, english ? "Use color" : "自定义颜色", () =>
        {
            if (rgb.Text.Length != 6 || !int.TryParse(rgb.Text, System.Globalization.NumberStyles.HexNumber, null, out var value)) return;
            color = value | unchecked((int)0xff000000); swatch.Text = "#" + rgb.Text.ToUpperInvariant();
        });
        var timeline = Row(root); var controls = Row(root);
        var delay = Field(controls, "180"); Label(controls, "ms");
        Label(controls, english ? "Head x y w h" : "头区 x y 宽 高");
        var rect = Field(controls); rect.Width = 125;
        var state = Label(root, "");
        var files = Row(root);
        int index = 0; string id = "idle"; var frames = book.Get(id);
        Cell Current() => frames[index];
        var undo = new List<Cell>();
        void Snapshot() { if (undo.Count >= 25) undo.RemoveAt(0); undo.Add(Current().Copy()); }
        Cell? lastPreview = null;
        void Preview()
        {
            int total = frames.Sum(c => c.Ms); long age = Environment.TickCount64 % total;
            foreach (var c in frames) if ((age -= c.Ms) < 0) { if (lastPreview != c) { preview.Source = c.Image(); lastPreview = c; } break; }
        }
        void Refresh()
        {
            var c = Current();
            grid.Height = grid.Width * c.H / c.W; preview.Height = preview.Width * c.H / c.W;
            bool actor = id is not ("wear" or "bed");
            loop.IsChecked = book.Loops.Contains(id); loop.IsEnabled = rect.IsEnabled = delay.IsEnabled = actor;
            mark.Text = $"{c.W} × {c.H}   ·   {index + 1} / {frames.Count}";
            lastPreview = null; image.Source = c.Image(); ghost.Source = onion.IsChecked == true && index > 0 ? frames[index - 1].Image() : null;
            delay.Text = c.Ms.ToString(); rect.Text = string.Join(" ", c.Head);
            timeline.Children.Clear();
            for (int j = 0; j < frames.Count; j++) { int n = j; Btn(timeline, (n + 1).ToString(), () => { index = n; undo.Clear(); Refresh(); }, n == index); }
            Preview();
        }
        void Commit()
        {
            if (int.TryParse(delay.Text, out int t) && t >= 30 && t <= 3000) Current().Ms = t;
            else state.Text = english ? "Use 30–3000 ms" : "请填写 30–3000 毫秒";
            var v = rect.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(x => int.TryParse(x, out int z) ? z : -1).ToArray();
            if (v.Length == 4 && v.All(x => x >= 0 && x <= 96) && v[2] * v[3] > 0 && v[0] + v[2] <= 96 && v[1] + v[3] <= 96) Current().Head = v;
            else state.Text = english ? "Invalid head bounds" : "头区无效，保留原值";
            delay.Text = Current().Ms.ToString(); rect.Text = string.Join(" ", Current().Head);
        }
        rect.LostKeyboardFocus += (_, _) => Commit(); delay.LostKeyboardFocus += (_, _) => Commit();
        select.SelectionChanged += (_, _) => { id = (string)select.SelectedItem; index = 0; frames = book.Get(id); undo.Clear(); Refresh(); };
        onion.Click += (_, _) => Refresh(); loop.Click += (_, _) => { if (loop.IsChecked == true) book.Loops.Add(id); else book.Loops.Remove(id); };
        (int x, int y)? lastPixel = null;
        void PaintAt(MouseEventArgs e)
        {
            if (!grid.IsMouseCaptured) return;
            var c = Current(); var pos = e.GetPosition(grid);
            int x = Math.Clamp((int)(pos.X * c.W / grid.ActualWidth), 0, c.W - 1), y = Math.Clamp((int)(pos.Y * c.H / grid.ActualHeight), 0, c.H - 1);
            var start = lastPixel ?? (x, y);
            int span = Math.Max(1, Math.Max(Math.Abs(start.x - x), Math.Abs(start.y - y)));
            for (int j = 0; j <= span; j++)
            {
                int u = start.x + (x - start.x) * j / span, v = start.y + (y - start.y) * j / span;
                c.Pixels[v * c.W + u] = e.RightButton == MouseButtonState.Pressed ? 0 : color;
            }
            lastPixel = (x, y); lastPreview = null; image.Source = c.Image();
        }
        grid.MouseDown += (_, e) => { Snapshot(); lastPixel = null; grid.CaptureMouse(); PaintAt(e); };
        grid.MouseMove += (_, e) => PaintAt(e); grid.MouseUp += (_, _) => grid.ReleaseMouseCapture();
        Btn(edits, english ? "Undo" : "撤销", () => { if (undo.Count > 0) { frames[index] = undo[^1]; undo.RemoveAt(undo.Count - 1); Refresh(); } });
        Btn(edits, english ? "Mirror" : "镜像", () => { Snapshot(); Current().Mirror(); Refresh(); });
        Btn(edits, english ? "Clear" : "清空帧", () => { Snapshot(); Array.Clear(Current().Pixels); Refresh(); });
        Btn(edits, english ? "Base cat" : "猫咪底稿", () =>
        {
            if (Current().W != 96) return; Snapshot(); var a = actions[id]; var i = index % a.Frames.Length;
            Current().Load(FrameSource(null, a.Frames[i])); Current().Head = [.. a.Heads[i]]; Refresh();
        });
        Btn(edits, english ? "Recolor fur" : "替换毛色", () =>
        {
            Snapshot(); var pixels = Current().Pixels;
            for (int i = 0; i < pixels.Length; i++) if ((pixels[i] & 0xffffff) is 0xfab361 or 0xea8947) pixels[i] = color;
            Refresh();
        });
        void Insert(bool copy)
        {
            if (Current().W != 96 || frames.Count >= 48) return;
            var c = copy ? Current().Copy() : new Cell(96, 96); frames.Insert(++index, c); undo.Clear(); Refresh();
        }
        Btn(controls, english ? "+ Frame" : "新帧", () => Insert(false));
        Btn(controls, english ? "Copy" : "复制", () => Insert(true));
        Btn(controls, english ? "Delete" : "删帧", () => { if (frames.Count > 1) { frames.RemoveAt(index); index = Math.Max(0, index - 1); undo.Clear(); Refresh(); } });
        byte[] Encode()
        {
            Commit();
            var spec = new PackInfo(1, name.Text.Trim(), greetingField.Text, Models.Personas.Keys.ElementAt(style.SelectedIndex), null, null, null, (Temper)behavior.SelectedIndex);
            var data = book.Export(spec, actions);
            _ = ReadPack(data); return data;
        }
        Btn(files, english ? "Save as .milipack" : "导出 .milipack", () =>
        {
            string? temp = null;
            try
            {
                var data = Encode();
                var save = new Microsoft.Win32.SaveFileDialog { Filter = "MiliDesk|*.milipack", DefaultExt = ".milipack", OverwritePrompt = true };
                if (save.ShowDialog(w) != true) return;
                if (!save.FileName.EndsWith(".milipack", StringComparison.OrdinalIgnoreCase) || new Uri(save.FileName).IsUnc) throw new InvalidDataException();
                temp = save.FileName + "." + Guid.NewGuid().ToString("N") + ".tmp";
                File.WriteAllBytes(temp, data); File.Move(temp, save.FileName, true);
                state.Text = english ? "Saved. Open in Workshop to apply." : "已保存，回到工坊选择资源包并应用。";
            }
            catch { state.Text = english ? "Check idle, visible pixels, file access and limits." : "请检查 idle、每帧可见像素、512 帧限制或文件权限。"; }
            finally { try { if (temp != null && File.Exists(temp)) File.Delete(temp); } catch (IOException) { } }
        }, true);
        Btn(files, english ? "Close" : "关闭", w.Close);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) };
        timer.Tick += (_, _) => Preview(); w.Closed += (_, _) => timer.Stop(); timer.Start(); Refresh();
        if (smoke)
        {
            Current().Load(FrameSource(null, "idle_0.png")); Insert(true); Current().Mirror();
            var roundtrip = ReadPack(Encode());
            File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), $" editor={roundtrip.Data.Poses["idle"].Frames.Length == 2}");
            w.Loaded += (_, _) => w.Close();
        }
        w.ShowDialog();
    }
}
