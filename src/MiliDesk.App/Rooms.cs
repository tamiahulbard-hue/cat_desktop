using System.Windows;
using System.IO;
using System.Text.Json;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using MiliDesk.Core;
namespace MiliDesk.App;

public sealed partial class Pet
{
    bool away;
    Canvas furnishings = null!;
    static Canvas LayerCanvas(Grid scene)
    {
        var canvas = new Canvas { Width = 192, Height = 116, ClipToBounds = true };
        scene.Children.Add(new Viewbox { Child = canvas });
        return canvas;
    }
    record Decor(string Name, string En, string Pose);
    static readonly Decor[] collection = JsonSerializer.Deserialize<Decor[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "assets", "furniture.json")), JsonSerializerOptions.Web)!;
    string ItemName(int i) => i >= 8 ? (english ? collection[i - 8].En : collection[i - 8].Name) : (english ? new[] { "Bed", "Tower", "Aquarium", "Box", "Music", "Lamp", "Shelf", "Plant" } : new[] { "猫窝", "爬架", "鱼缸", "纸箱", "留声机", "台灯", "书架", "植物" })[i];
    void RefreshLayout()
    {
        furnishings.Children.Clear();
        var h = cat.Home;
        foreach (var (id, pos) in h.Rooms.GetValueOrDefault(h.Room) ?? [])
        {
            int icon = id == 5 && h.Lamp ? 8 : id == 7 && h.Water >= 1 ? h.Water >= 4 ? 10 : 9 : id;
            var img = new Image { Width = 40, Height = 40, Source = Sprite((id >= 8 ? "decor" : "item") + icon), Cursor = Cursors.Hand, ToolTip = ItemName(id) };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.NearestNeighbor);
            furnishings.Children.Add(img);
            Canvas.SetLeft(img, pos.X); Canvas.SetTop(img, pos.Y);
            Point origin = default; double left = 0, top = 0;
            img.MouseLeftButtonDown += (_, e) => { origin = e.GetPosition(furnishings); left = Canvas.GetLeft(img); top = Canvas.GetTop(img); img.CaptureMouse(); };
            img.MouseMove += (_, e) =>
            {
                if (!img.IsMouseCaptured) return;
                var delta = e.GetPosition(furnishings) - origin;
                Canvas.SetLeft(img, Math.Clamp(left + delta.X, 0, 152)); Canvas.SetTop(img, Math.Clamp(top + delta.Y, 0, 76));
            };
            img.MouseLeftButtonUp += (_, e) =>
            {
                if (!img.IsMouseCaptured) return;
                img.ReleaseMouseCapture();
                if ((e.GetPosition(furnishings) - origin).Length < 2) UseFurniture(id);
                h.Place(id, Canvas.GetLeft(img), Canvas.GetTop(img)); Save(); RefreshLayout();
            };
            img.MouseRightButtonUp += (_, _) => { h.Rooms[h.Room].Remove(id); RefreshLayout(); Save(); };
        }
    }
    void UseFurniture(int id)
    {
        string[] poses = ["nap", "climb", "curious", "boxin", "dance", "blink", "read", "sniff"];
        if (id == 0) cat.Energy = Math.Min(100, cat.Energy + 1);
        if (id == 4) Play("bell");
        if (id == 5) cat.Home.Lamp = !cat.Home.Lamp;
        if (id == 7) note.Text = english ? $"Focus rounds · {cat.Home.Water}" : $"已浇水 {cat.Home.Water} 次，每轮专注浇水一次。";
        Wake(); touch = id < 8 ? poses[id] : collection[id - 8].Pose;
        if (!ActiveActions.ContainsKey(touch)) touch = ActiveActions.ContainsKey("curious") ? "curious" : "idle";
    }
    void Design()
    {
        var h = cat.Home;
        var p = new StackPanel { Margin = new(16) }; var w = Sheet(english ? "Decorate" : "房间布置", p, 425); w.Owner = panel;
        var names = english ? new[] { "Bedroom", "Lounge", "Study", "Balcony", "Garden", "Cabin", "Library", "Pier", "Lodge", "Bakery", "Observatory", "Museum" } : new[] { "卧室", "客厅", "书房", "阳台", "花园", "森林小屋", "山林图书馆", "海滨露台", "雪峰壁炉", "小镇面包房", "观星台", "石廊博物馆" };
        int page = 0;
        void Refresh()
        {
            p.Children.Clear();
            Label(p, english ? "Select a room" : "选择房间", true);
            var row = Row(p);
            for (int i = 0; i < House.RoomCount; i++)
            {
                int id = i; Btn(row, names[i], () => { h.Room = id; Save(); UpdateHome(); RefreshLayout(); Refresh(); }, h.Room == i);
            }
            Label(p, english ? $"Fish {h.Fish} · tap to place" : "小鱼干 " + h.Fish + " · 选择家具摆放，再次选择可收起", true);
            var nav = Row(p);
            Btn(nav, "◀", () => { page = (page + 4) % 5; Refresh(); });
            Label(nav, $"   {page + 1} / 5   ");
            Btn(nav, "▶", () => { page = (page + 1) % 5; Refresh(); });
            var items = Add(p, new System.Windows.Controls.Primitives.UniformGrid { Columns = 4 });
            for (int i = 16 * page; i < 16 * page + 16; i++)
            {
                int id = i; bool shown = h.Rooms.GetValueOrDefault(h.Room)?.ContainsKey(i) == true;
                var choice = Btn(items, ItemName(i) + (h.Furniture.Contains(i) ? "" : " · 3"), () =>
                {
                    if (shown) h.Rooms[h.Room].Remove(id);
                    else if (!h.Place(id, 4 + id % 4 * 48, 26 + id / 4 % 2 * 45)) { Label(p, english ? "Not enough fish" : "小鱼干不够"); return; }
                    Save(); RefreshLayout(); UpdateHome(); Refresh();
                }, shown);
                choice.Padding = new(2); choice.Margin = new(2);
                var content = new StackPanel(); choice.Content = content;
                var im = Add(content, new Image { Width = 44, Height = 44, Source = Sprite((i >= 8 ? "decor" : "item") + i) });
                RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.NearestNeighbor);
                Add(content, new TextBlock { Text = ItemName(i) + (h.Furniture.Contains(i) ? "" : " · 3"), TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center });
            }
            Label(p, english ? "Close to drag, tap or right-click furniture. Focus to grow plants." : "关闭后直接拖动屋内家具，左键互动，右键收起。专注 1 轮发芽，4 轮开花。");
            Btn(p, english ? "Done" : "完成", w.Close, true);
        }
        Refresh(); w.ShowDialog();
    }
    void Album()
    {
        var p = new StackPanel { Margin = new(16) };
        var w = Sheet(english ? "Album" : "纪念相册", p); w.Owner = panel;
        Btn(p, english ? "Mini theatre · GIF" : "像素小剧场 · GIF 合影", TheatreAlbum, true);
        Label(p, english ? "Days together · 7 / 30 / 100" : "相伴 7、30、100 天解锁纪念卡", true);
        if (cat.Home.Cake is DateOnly anniversary)
        {
            Add(p, new Image { Source = Sprite("cake"), Height = 96 });
            Label(p, (english ? "Birthday picnic · " : "生日野餐 · ") + anniversary.ToString("yyyy-MM-dd"));
        }
        foreach (int days in cat.Home.Cards)
        {
            var art = Add(p, new Grid { Height = 184 });
            art.Children.Add(new Image { Source = Sprite(days == 7 ? "day" : days == 30 ? "room4day" : "room5night") });
            var a = ActiveActions.GetValueOrDefault(days == 7 ? "wave" : days == 30 ? "dance" : "gift") ?? ActiveActions["idle"];
            art.Children.Add(new Image { Source = FrameSource(skin, a.Frames[0]), Height = 105 });
            art.Children.Add(new TextBlock { Text = $"  {prefs.Name}  ·  {days} " + (english ? "days" : "天") + "  ", Background = Paper, Foreground = Ink, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Padding = new(6) });
        }
        w.ShowDialog();
    }
}
