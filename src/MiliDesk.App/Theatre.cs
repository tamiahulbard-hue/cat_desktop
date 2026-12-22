using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MiliDesk.Core;
using MiliDesk.Windows;
namespace MiliDesk.App;

public sealed partial class Pet
{
    readonly Story[] scripts = Story.Load(Path.Combine(Assets, "stories.json"));
    Performance? show;
    Window? stage;
    double nextShow, justFed, returned, finishedTogether;
    readonly HashSet<string> studioFiles = Directory.GetFiles(Path.Combine(Assets, "studio"), "*.png").Select(f => Path.GetFileNameWithoutExtension(f)).ToHashSet();
    void Cut()
    {
        stage?.Close(); stage = null; show = null; nextShow = clock.Seconds + 45;
    }
    bool Trigger(Story s, Buddy? buddy, DateTimeOffset now)
    {
        var d = DateOnly.FromDateTime(now.Date);
        var f = prefs.Family;
        var season = prefs.Landscape.Enabled && clock.Seconds >= clearUntil ? localSeason : Season.Automatic;
        var holiday = prefs.Landscape.Enabled ? festival : null;
        int score = buddy == null ? 0 : f.Bond(buddy.Id);
        bool evening = now.Hour >= 20 || now.Hour < 5;
        if (night) return s.Condition == "dream" && prefs.Theatre.Dreams && motion.Sleeping;
        return s.Condition switch
        {
            "space" => true,
            "yarn" => prop?.Kind == ToyKind.Yarn,
            "late" => evening && desktop.Idle < 60,
            "energetic" => cat.Energy >= 65,
            "aloof" => cat.Temper == Temper.Aloof && motion.Near > 1,
            "new" => score < 2,
            "bedtime" => score >= 60 && prefs.Sleeping(now.AddMinutes(30), clock.Zone),
            "friends" => score >= 40,
            "fed" => clock.Seconds < justFed,
            "dispute" => f.Encounters.LastOrDefault(e => Family.Pair(e.A, e.B) == Family.Pair(f.Active, buddy?.Id ?? -1))?.Kind == Interaction.Dispute,
            "spring" => season == Season.Spring && motion.Anchor != null,
            "butterfly" => prop?.Kind == ToyKind.Butterfly || season == Season.Spring,
            "glow" => season == Season.Summer && evening,
            "leaf" or "pile" => season == Season.Autumn,
            "snow" or "relay" => season == Season.Winter,
            "rain" => season == Season.Rain,
            "puddle" or "dry" => season == Season.Puddle,
            "stars" => evening && season != Season.Rain,
            "lantern" => holiday == MiliDesk.Core.Effect.Lantern,
            "cake" => holiday == MiliDesk.Core.Effect.Cake,
            "pumpkin" => holiday == MiliDesk.Core.Effect.Pumpkin,
            "stocking" => holiday == MiliDesk.Core.Effect.Stocking,
            "birthday" => cat.Home.Cake == d,
            "idle" => desktop.Idle > 300,
            "return" => clock.Seconds < returned,
            "graduate" => clock.Seconds < finishedTogether,
            _ => false
        };
    }
    bool StageTick()
    {
        double now = clock.Seconds;
        var p = prefs.Theatre;
        bool off = prefs.Work.Working || prefs.Trips.Current != null || panel != null || !p.Enabled || prefs.Still || !auto || prefs.Quiet || desktop.Locked || desktop.Full || focus || paused || drag ||
            inside || hidden || wand || carrying || grab != null || touch != null || onboarding != null || motion.NoSpace || motion.Moving ||
            motion.Interacting || buddies.Any(b => b.Touch != null) || tray.ContextMenuStrip?.Visible == true;
        if (show != null)
        {
            bool blocked = off || (night != (show.Story.Id == 27)) || show.Record.Lead != prefs.Family.Active ||
                show.Record.Guest is int guest && !buddies.Any(b => b.Id == guest) || show.Story.Id == 2 && prop?.Kind != ToyKind.Yarn;
            if (!show.Advance(now, blocked, p))
            {
                if (!blocked) Save();
                Cut(); return false;
            }
            var age = show.Age(now);
            var (lead, other) = show.Story.At(age);
            var friend = buddies.FirstOrDefault(b => b.Id == show.Record.Guest);
            var x = friend == null ? motion.X + (motion.Left ? -1 : 1) * scale * 26 : (motion.X + friend.State.X) * .5;
            if (motion.Anchor is { } anchor && desktop.Front != anchor || friend != null && (friend.State.NoSpace || friend.State.Moving)) { Cut(); return false; }
            var ms = show.Story.PoseMilliseconds(age);
            Paint(lead, ms, friend == null ? motion.Left : motion.X > friend.State.X);
            if (friend != null && other != null)
            {
                var looks = friend.Look?.Data.Poses.Count > 0 ? friend.Look.Data.Poses : actions;
                var clip = looks.GetValueOrDefault(other) ?? looks["idle"];
                friend.Art.Source = FrameSource(friend.Look, clip.Frames[clip.Frame(ms)]);
                friend.Art.RenderTransform = new ScaleTransform(friend.State.X > motion.X ? -1 : 1, 1);
                friend.Frame = -1;
            }
            var cue = show.Story.PropAt(age);
            x += cue.Right * scale * (friend == null && motion.Left ? -1 : 1);
            if (stage == null) { stage = Float(new Image(), true); stage.Show(); }
            ((Image)stage.Content).Source = Sprite(studioFiles.Contains(cue.Sprite) ? cue.Sprite : show.Story.Prop);
            int side = scale * 18;
            var work = desktop.Nearest(motion.X, motion.Y).Work;
            int leftProp = (int)x - side / 2, topProp = (int)motion.Y - side - (int)Math.Round(cue.Up * scale);
            if (leftProp < work.L || leftProp + side > work.R || topProp < work.T || topProp + side > work.B ||
                prefs.KeepClear is { } z && leftProp < z.R && leftProp + side > z.L && topProp < z.B && topProp + side > z.T) { Cut(); return false; }
            Native.Place(new WindowInteropHelper(stage).Handle, leftProp, topProp, side);
            return true;
        }
        if (off || now < nextShow || panel != null || clock.UtcNow - launched < TimeSpan.FromSeconds(30)) return false;
        nextShow = now + 12;
        var buddy = buddies.FirstOrDefault(b => !b.State.Moving && b.Window.IsVisible && b.State.Y == motion.Y && !b.State.Interacting && Math.Abs(b.State.X - motion.X) < 90 * scale);
        var local = clock.UtcNow.ToLocalTime();
        var available = actions.Keys.ToHashSet();
        var story = scripts.Where(s => s.Available(buddy == null ? 1 : 2, available, studioFiles) && p.CanShow(s, local) && Trigger(s, buddy, local))
            .OrderByDescending(s => s.Id is 26 or 29 or 30 or 6).ThenBy(_ => choices.Next(0, 1000)).FirstOrDefault();
        if (story == null) return false;
        var record = new ShowRecord(Guid.NewGuid(), story.Id, prefs.Family.Active, story.Guest.Length > 0 ? buddy?.Id : null, local.ToUniversalTime(), choices.Next(0, 10000));
        show = new(story, record, now); ClearAir(); motion.Interrupt(); cat.Life.Cancel();
        return false;
    }
    BitmapSource[] Compose(Story s, Skin? first, Skin? second, int seed)
    {
        var frames = new List<BitmapSource>();
        for (int j = 0; j < 30; j++)
        {
            var v = new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.NearestNeighbor);
            using (var dc = v.RenderOpen())
            {
                dc.DrawImage(Sprite((seed & 1) == 0 ? "room4day" : "room5night"), new Rect(0, 0, 192, 116));
                var pair = s.At(j * .2);
                void Actor(string id, Skin? style, int x, bool mirror)
                {
                    var clips = style?.Data.Poses.Count > 0 ? style.Data.Poses : actions;
                    var action = clips.GetValueOrDefault(id) ?? clips[s.Fallback];
                    double dy = id is "pounce" or "leap" ? -Math.Abs(Math.Sin(j * .7)) * 16 : 0;
                    if (mirror) dc.PushTransform(new ScaleTransform(-1, 1, x + 37, 0));
                    dc.DrawImage(FrameSource(style, action.Frames[action.Frame(s.PoseMilliseconds(j * .2))]), new Rect(x, 33 + dy, 74, 74));
                    if (mirror) dc.Pop();
                }
                Actor(pair.Lead, first, pair.Guest == null ? 47 : 13, false);
                if (pair.Guest != null) Actor(pair.Guest, second, 106, true);
                var cue = s.PropAt(j * .2);
                double x = (pair.Guest == null ? 110 : 82) + Math.Round(cue.Right * 74 / 48);
                dc.DrawImage(Sprite(studioFiles.Contains(cue.Sprite) ? cue.Sprite : s.Prop), new Rect(x, 73 - Math.Round(cue.Up * 74 / 48), 28, 28));
            }
            var im = new RenderTargetBitmap(192, 116, 96, 96, PixelFormats.Pbgra32); im.Render(v); im.Freeze(); frames.Add(im);
        }
        return frames.ToArray();
    }
    static void WriteGif(string file, BitmapSource[] frames)
    {
        if (frames.Length is 0 or > 30 || frames.Any(f => f.PixelWidth != 192 || f.PixelHeight != 116)) throw new InvalidDataException();
        var encoder = new GifBitmapEncoder();
        foreach (var im in frames)
        {
            var m = new BitmapMetadata("gif"); m.SetQuery("/grctlext/Delay", GifTiming.Delay);
            encoder.Frames.Add(BitmapFrame.Create(im, null, m, null));
        }
        using var bytes = new MemoryStream(); encoder.Save(bytes);
        if (bytes.Length > 4 * 1024 * 1024) throw new InvalidDataException();
        string tmp = file + "." + Guid.NewGuid() + ".tmp";
        try { File.WriteAllBytes(tmp, GifTiming.Apply(bytes.ToArray(), frames.Length)); File.Move(tmp, file, true); } finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }
    void TheatreAlbum()
    {
        var p = new StackPanel { Margin = new(14) }; var w = Sheet(english ? "Mini theatre" : "像素小剧场", p, 460); w.Owner = panel;
        Label(p, english ? "Rehearsal uses the current cast. GIFs contain artwork only." : "试演不会发奖。合影使用伙伴当前外观和像素背景，不截取桌面，也不显示名字。");
        var options = new List<(Story Play, ShowRecord? Record, string Name)>();
        string Name(Story s) => english ? s.En : s.Title;
        foreach (var r in prefs.Theatre.Album.AsEnumerable().Reverse())
            if (scripts.FirstOrDefault(s => s.Id == r.StoryId) is { } script) options.Add((script, r, $"{r.Utc.ToLocalTime():g} · {Name(script)}"));
        foreach (var s in scripts) options.Add((s, null, (english ? "Rehearsal " : "试演 ") + $"{s.Id:00} · {Name(s)}"));
        var select = Add(p, new ComboBox { ItemsSource = options.Select(x => x.Name).ToArray(), SelectedIndex = 0 });
        var img = Add(p, new Image { Height = 232 }); RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.NearestNeighbor);
        var status = Label(p, "");
        int index = 0;
        BitmapSource[] frames = [];
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        timer.Tick += (_, _) => { if (desktop.Locked || desktop.Full || hidden || paused || prefs.Still || focus || night || prefs.Quiet) { timer.Stop(); return; } img.Source = frames[++index % frames.Length]; };
        void PreviewShow()
        {
            timer.Stop(); frames = []; img.Source = null; index = 0;
            var (s, r, _) = options[select.SelectedIndex];
            int? guest = r?.Guest ?? buddies.FirstOrDefault()?.Id;
            if (!s.Available(guest == null ? 1 : 2, actions.Keys.ToHashSet(), studioFiles)) { status.Text = english ? "Invite a second pet or check assets." : "请邀请一位伙伴同屏或检查素材。"; return; }
            try
            {
                frames = Compose(s, r == null ? skin : Look(r.Lead), guest is { } id && s.Guest.Length > 0 ? Look(id) : null, r?.Seed ?? s.Id);
                img.Source = frames[0]; status.Text = "192 × 116 · 30 frames · 6 s";
                if (!prefs.Still && !paused && !focus && !night && !hidden && !prefs.Quiet) timer.Start();
            }
            catch { status.Text = english ? "Could not load artwork." : "无法载入该组素材。"; }
        }
        var row = Row(p);
        Btn(row, english ? "Play" : "播放", PreviewShow);
        Btn(row, english ? "Save GIF" : "保存 GIF", () =>
        {
            if (frames.Length == 0) return;
            var dialog = new Microsoft.Win32.SaveFileDialog { Filter = "GIF|*.gif", FileName = "MiliDesk.gif" };
            if (dialog.ShowDialog(w) != true) return;
            try { WriteGif(dialog.FileName, frames); status.Text = english ? "Saved" : "已保存"; } catch { status.Text = english ? "Could not save" : "导出失败，原文件保留"; }
        }, true);
        Btn(row, english ? "Close" : "取消", w.Close);
        w.Closed += (_, _) => timer.Stop();
        select.SelectionChanged += (_, _) => PreviewShow();
        PreviewShow(); w.ShowDialog();
    }
}
