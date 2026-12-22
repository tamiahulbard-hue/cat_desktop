using System.IO;
using System.Text.Json;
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
    record Skin(ResourcePack Data, Dictionary<string, BitmapSource> Images);
    Skin? skin;
    string CustomPath => SkinPath(prefs.Family.Active);
    string RabbitPath => Path.Combine(Assets, "workshop", "snowdrop.milipack");
    const string Repo = "https://github.com/tamiahulbard-hue/cat_desktop";
    Skin ReadPack(byte[] bytes)
    {
        var pack = ResourcePack.Read(bytes, actions);
        Dictionary<string, BitmapSource> pictures = new(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in pack.Images)
        {
            using var data = new MemoryStream(entry.Value, false);
            var image = new PngBitmapDecoder(data, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad).Frames[0];
            image.Freeze(); pictures.Add(entry.Key, image);
        }
        foreach (var a in pack.Poses.Values)
        {
            foreach (var file in a.Frames)
            {
                var frame = pictures[file]; var pixels = new byte[96 * 96 * 4];
                var source = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
                source.CopyPixels(pixels, 384, 0);
                if (!Enumerable.Range(0, 9216).Any(i => pixels[i * 4 + 3] > 127)) throw new InvalidDataException();
            }
        }
        return new(pack, pictures);
    }
    static byte[] ReadBytes(string file)
    {
        using var stream = File.OpenRead(file);
        if (stream.Length > 12 * 1024 * 1024) throw new InvalidDataException();
        byte[] data = new byte[(int)stream.Length]; stream.ReadExactly(data); return data;
    }
    void RestoreSkin()
    {
        try
        {
            skin = Look(prefs.Family.Active);
        }
        catch { skin = null; }
    }
    Dictionary<string, ActionSet> ActiveActions => skin?.Data.Poses.Count > 0 ? skin.Data.Poses : actions;
    void ApplySkin(Skin? next, byte[]? bytes)
    {
        if (next != null && bytes != null)
        {
            var tmp = CustomPath + ".tmp"; File.WriteAllBytes(tmp, bytes); File.Move(tmp, CustomPath, true);
        }
        else File.Delete(CustomPath);
        skin = next ?? Look(prefs.Family.Active); frame = -1; Draw(); UpdateHome(); Forget();
        if (next?.Data.Info.Greeting is { } hello) { greeting = hello; RenderChat(); }
        Save();
    }
    void Workshop()
    {
        var list = new StackPanel { Margin = new(14) };
        var w = new Window
        {
            Owner = panel,
            Title = Tr("创意工坊"),
            Width = 414,
            Height = Math.Min(670, SystemParameters.WorkArea.Height),
            Background = Paper,
            AllowDrop = true,
            Content = new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto },
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        Label(list, "拖入一个 .milipack 文件，预览后点击应用。", true);
        var info = Label(list, "");
        var picture = Add(list, new Image { Height = 168, Width = 168 });
        RenderOptions.SetBitmapScalingMode(picture, BitmapScalingMode.NearestNeighbor);
        var preview = Row(list);
        var bed = Add(preview, new Image { Width = 144, Height = 87, Stretch = Stretch.Uniform });
        var ornament = Add(preview, new Image { Width = 80, Height = 80, Stretch = Stretch.Uniform });
        preview.Visibility = Visibility.Collapsed;
        var select = Add(list, new ComboBox { Padding = new(6) });
        var set = Row(list);
        var apply = Row(list);
        var status = Label(list, "");
        byte[]? bytes = null;
        Skin? candidate = null;
        int ticket = 0; bool loaded = false;
        async Task Choose(string? file)
        {
            int epoch = ++ticket;
            preview.Visibility = Visibility.Collapsed; loaded = false; status.Text = Tr("正在载入…"); picture.Source = null;
            try
            {
                byte[]? raw = null; Skin? next = null;
                if (file != null)
                {
                    if (!file.EndsWith(".milipack", StringComparison.OrdinalIgnoreCase) || new Uri(file).IsUnc) throw new InvalidDataException();
                    (raw, next) = await Task.Run(() => { var data = ReadBytes(file); return (data, ReadPack(data)); });
                }
                if (ticket != epoch) return;
                if (file == null && prefs.Family.Kind(prefs.Family.Active) != 0)
                {
                    var original = Species(prefs.Family.Active)!;
                    next = await Task.Run(() => ReadPack(ReadBytes(original)));
                    if (ticket != epoch) return;
                }
                candidate = next; bytes = raw; loaded = true;
                var data = next?.Data.Info;
                info.Text = data == null ? Tr("米粒 · 默认") : data.Name + "   " + (data.Actions?.Count ?? 0) + " " + Tr("组动作") + "   " + Tr(data.Personality ?? "");
                select.ItemsSource = (next?.Data.Poses.Count > 0 ? next.Data.Poses : actions).Keys;
                select.SelectedItem = "idle"; status.Text = data?.Greeting ?? "";
                bed.Source = data?.Furniture != null ? next!.Images[data.Furniture] : null;
                ornament.Source = data?.Accessory != null ? next!.Images[data.Accessory] : null;
                preview.Visibility = bed.Source != null || ornament.Source != null ? Visibility.Visible : Visibility.Collapsed;
            }
            catch { if (ticket == epoch) status.Text = Tr("资源包无效，当前宠物已保留。"); }
        }
        Btn(set, english ? "Default" : "原始外观", async () => await Choose(null)); Btn(set, "雪团兔", async () => await Choose(RabbitPath));
        Btn(set, "选择资源包", async () =>
        {
            var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "MiliDesk|*.milipack" };
            if (dialog.ShowDialog(w) == true) await Choose(dialog.FileName);
        });
        Btn(apply, "应用外观", () =>
        {
            if (!loaded) return;
            try { ApplySkin(candidate, bytes); status.Text = Tr("外观已保存"); } catch { status.Text = Tr("无法保存外观"); }
        }, true);
        Btn(apply, "采用推荐性格", () =>
        {
            if (loaded && candidate?.Data.Info.Personality is { } choice)
            {
                prefs.Character = choice; Forget(); Save(); status.Text = Tr(choice);
            }
        });
        Btn(list, english ? "Open pixel studio" : "打开像素工作室", () => PixelStudio(w, loaded ? candidate : null), true);
        Btn(apply, english ? "Use temperament" : "采用日常性格", () =>
        {
            if (loaded && candidate?.Data.Info.Behavior is { } t) { cat.Temper = t; Save(); status.Text = english ? "Applied" : "已采用"; }
        });
        Btn(list, "社区作品与制作说明 ↗", () => Browse(Repo + "/blob/main/docs/WORKSHOP.md"));
        Label(list, "只在手动检查更新时向 GitHub 查询版本，不会自动安装。");
        Btn(list, "检查更新", async () =>
        {
            try
            {
                var payload = await http.GetStringAsync("https://api.github.com/repos/tamiahulbard-hue/cat_desktop/releases?per_page=30", stop.Token);
                using var json = JsonDocument.Parse(payload);
                var current = typeof(Pet).Assembly.GetName().Version!;
                var latest = json.RootElement.EnumerateArray().Where(x => !x.GetProperty("draft").GetBoolean() && !x.GetProperty("prerelease").GetBoolean())
                    .Select(x => x.GetProperty("tag_name").GetString() ?? "")
                    .Select(t => Version.TryParse(t.TrimStart('v').Split('-')[0], out var version) ? version : null).Max();
                if (w.IsVisible && latest > current && MessageBox.Show(w, english ? $"Open GitHub for {latest}?" : $"发现 {latest}，前往 GitHub 下载页？", "MiliDesk", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes) Browse(Repo + "/releases/latest");
                if (w.IsVisible) status.Text = latest == null ? Tr("暂无版本") : Tr("可下载版本") + " " + latest + "  ·  " + (latest > current ? Tr("有新版本") : Tr("当前版本已是最新"));
            }
            catch { if (w.IsVisible) status.Text = Tr("检查失败，请稍后重试"); }
        });
        Btn(list, "前往下载页 ↗", () => Browse(Repo + "/releases"));
        w.Drop += async (_, e) => { if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length == 1) await Choose(files[0]); };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) };
        timer.Tick += (_, _) =>
        {
            if (!loaded || select.SelectedItem is not string id) return;
            var poses = candidate?.Data.Poses.Count > 0 ? candidate.Data.Poses : actions;
            if (!poses.TryGetValue(id, out var clip)) return;
            var file = clip.Frames[clip.Frame(Environment.TickCount64 % clip.DurationMs.Sum())];
            if (candidate?.Data.Poses.Count > 0) picture.Source = candidate.Images[file];
            else
            {
                picture.Source = FrameSource(null, file);
            }
        };
        w.Closed += (_, _) => { ticket++; timer.Stop(); };
        w.Loaded += async (_, _) => await Choose(File.Exists(CustomPath) ? CustomPath : null);
        timer.Start();
        if (smoke)
        {
            var close = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
            close.Tick += (_, _) =>
            {
                close.Stop();
                File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), $" workshop={loaded && picture.Source != null && bed.Source != null}");
                w.Close();
            };
            close.Start();
        }
        w.ShowDialog();
    }
    static void Browse(string url) => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
}
