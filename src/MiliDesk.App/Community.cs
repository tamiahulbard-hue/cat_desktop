using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MiliDesk.Core;
using MiliDesk.Infrastructure;
namespace MiliDesk.App;

public sealed partial class Pet
{
    readonly Dictionary<int, byte[]?> previousLooks = [];
    void Community()
    {
        var root = Path.Combine(Assets, "community");
        var cache = Path.Combine(folder, "catalog.json");
        var remote = new Catalog(http);
        int petId = prefs.Family.Active;
        var p = new StackPanel { Margin = new(14) };
        var w = Sheet(english ? "Community workshop" : "社区工坊", p, 510); w.Owner = panel;
        Label(p, english ? "Offline by default. Online browsing contacts GitHub for the list and selected previews. No account, uploads or scripts." : "默认离线。主动浏览在线目录时连接 GitHub，点击预览只获取所选缩略图。不上传、不运行脚本。");
        var row = Row(p); var info = Label(p, "", true);
        var list = Add(p, new StackPanel());
        var preview = Add(p, new Image { Height = 150 }); RenderOptions.SetBitmapScalingMode(preview, BitmapScalingMode.NearestNeighbor);
        var status = Label(p, ""); var options = Row(p);
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        CancellationTokenSource? pending = null;
        void Cancel() { pending?.Cancel(); pending = null; }
        async Task Run(Func<CancellationToken, Task> action)
        {
            Cancel();
            using var current = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token); pending = current;
            status.Text = english ? "Loading…" : "载入中…";
            try { await action(current.Token); }
            catch (Exception) { if (!current.IsCancellationRequested) status.Text = english ? "Unavailable or invalid. Current look kept." : "网络不可用或校验失败，保留现有外观。"; }
            finally { if (ReferenceEquals(pending, current)) pending = null; }
        }
        void Guard(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (exiting || petId != prefs.Family.Active || !w.IsVisible) throw new OperationCanceledException();
        }
        void Render(Listing[] entries, bool online, string source)
        {
            list.Children.Clear(); info.Text = source; options.Children.Clear(); preview.Source = null; status.Text = "";
            if (entries.Length == 0) Label(list, english ? "No listings" : "暂无上架作品");
            foreach (var e in entries)
            {
                var line = Row(list);
                Btn(line, e.Title, () => _ = Run(async token =>
                {
                    options.Children.Clear(); preview.Source = null;
                    if (online && !source.StartsWith("GitHub", StringComparison.Ordinal))
                    {
                        var current = Catalog.Parse(await remote.Index(token));
                        if (!current.Contains(e)) throw new InvalidDataException();
                    }
                    var image = online ? await remote.Read(e, true, token) : ReadBytes(Path.Combine(root, e.Preview));
                    Catalog.Verify(e, image, true); Guard(token);
                    using var stream = new MemoryStream(image, false);
                    var frame = BitmapFrame.Create(stream, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad);
                    if (frame.PixelWidth != 96 || frame.PixelHeight != 96) throw new InvalidDataException();
                    preview.Source = frame;
                    status.Text = $"{e.Title} · {e.Type} · {e.Author} · {e.License}\nv{e.Version} · MiliDesk ≥ {e.Minimum} · {e.Size} B\n" +
                        (online ? Catalog.BaseUrl + e.File : "assets/community/" + e.File) + "\nSHA256  " + e.Sha256;
                    Btn(options, online ? (english ? "Download & check" : "下载并校验") : (english ? "Check offline pack" : "校验本地包"), () => _ = Run(async ct =>
                    {
                        if (online)
                        {
                            var latest = Catalog.Parse(await remote.Index(ct));
                            if (!latest.Contains(e)) throw new InvalidDataException();
                        }
                        byte[] pack = online ? await remote.Read(e, false, ct) : ReadBytes(Path.Combine(root, e.File));
                        Catalog.Verify(e, pack, false);
                        var parsed = await Task.Run(() => ReadPack(pack), ct); Guard(ct);
                        status.Text = english ? $"{e.Title} checked · {parsed.Data.Poses.Count} actions · local appearance only" :
                            $"{e.Title} 校验完成 · {parsed.Data.Poses.Count} 组动作 · 仅替换当前伙伴外观包";
                        options.Children.Clear();
                        Btn(options, english ? "Confirm & apply" : "确认应用", () =>
                        {
                            if (prefs.Family.Active != petId) return;
                            try
                            {
                                var backup = File.Exists(CustomPath) ? ReadBytes(CustomPath) : null;
                                ApplySkin(parsed, pack); previousLooks[petId] = backup;
                                status.Text = english ? "Applied" : "已应用，可恢复上一份外观。"; options.Children.Clear();
                            }
                            catch { status.Text = english ? "Apply failed" : "应用失败，请检查本地文件权限。"; }
                        }, true);
                    }), true);
                }));
                Label(line, $"{e.Type} · {e.Author}");
            }
        }
        void Local() => Render(Catalog.Parse(ReadBytes(Path.Combine(root, "index.json"))), false, english ? "Bundled" : "内置作品");
        Btn(row, english ? "Offline" : "本地", () => { Cancel(); try { Local(); } catch { status.Text = "Invalid index"; } });
        Btn(row, english ? "Online · GitHub" : "在线浏览 · GitHub", () => _ = Run(async token =>
        {
            var bytes = await remote.Index(token); Guard(token);
            var entries = Catalog.Parse(bytes);
            Render(entries, true, "GitHub · " + DateTime.Now.ToString("g"));
            var tmp = cache + ".tmp"; File.WriteAllBytes(tmp, bytes); File.Move(tmp, cache, true);
        }));
        Btn(row, english ? "Cache" : "上次目录", () =>
        {
            Cancel();
            try { Render(Catalog.Parse(ReadBytes(cache)), true, (english ? "Cache · Preview needs network · " : "缓存 · 预览需联网 · ") + File.GetLastWriteTime(cache).ToString("g")); }
            catch { status.Text = english ? "No saved catalog" : "没有可用缓存"; }
        });
        Btn(row, english ? "Cancel" : "取消请求", () => { Cancel(); status.Text = english ? "Cancelled" : "已取消"; options.Children.Clear(); });
        Btn(row, english ? "Undo this session" : "恢复本次替换前外观", () =>
        {
            Cancel();
            if (petId != prefs.Family.Active || !previousLooks.TryGetValue(petId, out var bytes)) { status.Text = english ? "No previous look" : "本次没有可恢复的外观"; return; }
            try { ApplySkin(bytes == null ? null : ReadPack(bytes), bytes); previousLooks.Remove(petId); options.Children.Clear(); status.Text = english ? "Restored" : "已恢复"; }
            catch { status.Text = english ? "Restore failed" : "恢复失败"; }
        });
        w.Closed += (_, _) => lifetime.Cancel();
        try { Local(); } catch { status.Text = english ? "Bundled catalog unavailable" : "本地目录不可用"; }
        if (smoke) w.Loaded += (_, _) =>
        {
            var items = Catalog.Parse(ReadBytes(Path.Combine(root, "index.json")));
            foreach (var e in items) { var bytes = ReadBytes(Path.Combine(root, e.File)); Catalog.Verify(e, bytes, false); _ = ReadPack(bytes); }
            File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), $" community={items.Length >= 4}");
            w.Close();
        };
        w.ShowDialog();
    }
}
