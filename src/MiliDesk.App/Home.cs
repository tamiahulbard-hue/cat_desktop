using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MiliDesk.Core;
namespace MiliDesk.App;

public sealed partial class Pet
{
    readonly Dictionary<string, BitmapSource> studio = new();
    StackPanel home = null!, shop = null!;
    Image roomCat = null!, scenery = null!, cushion = null!;
    TextBlock wallet = null!;
    readonly List<ProgressBar> meters = [];
    bool inside;
    TextBlock? display;
    Image? souvenir;
    BitmapSource Sprite(string id)
    {
        if (!studio.TryGetValue(id, out var b))
        {
            b = DecodeFile(Path.Combine(Assets, "studio", id + ".png")); studio[id] = b;
        }
        return b;
    }
    ImageSource Decorate(BitmapSource face, ActionSet action, int i, Care? owner = null, Skin? style = null)
    {
        int outfit = (owner ?? cat).Home.Costume;
        if (owner == null) style = skin;
        var accessory = style?.Data.Info.Accessory;
        if ((outfit <= 0 && accessory == null) || outfit > 8 || action.Id == "roll") return face;
        var pos = action.Heads[i];
        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.NearestNeighbor);
        using (var dc = visual.RenderOpen())
        {
            dc.DrawImage(face, new Rect(0, 0, 96, 96));
            dc.DrawImage(outfit == 0 ? style!.Images[accessory!] : Sprite("wear" + outfit), new Rect(pos[0] + pos[2] / 2 - 40, pos[1] - 9, 80, 80));
        }
        var result = new RenderTargetBitmap(96, 96, 96, 96, PixelFormats.Pbgra32);
        result.Render(visual); result.Freeze(); return result;
    }
    void EnterRoom()
    {
        Open(3); inside = true; Hide(); toy?.Hide();
        roomCat.Source = picture.Source;
    }
    void Outside() { inside = false; if (!Traveling && !hidden && !desktop.Locked && !desktop.Full) Show(); }
    void UpdateHome()
    {
        if (panel == null || wallet == null) return;
        var h = cat.Home;
        if (souvenir != null) souvenir.Source = prefs.Trips.Display is int item && prefs.Trips.Inventory.ContainsKey(item) ? Sprite("find" + item) : null;
        if (display != null) display.Text = prefs.Trips.Display is int key && prefs.Trips.Inventory.ContainsKey(key) ? $"★ {Route.All[key / 10].Item(key % 10, english)} ×{prefs.Trips.Inventory[key]}" : "";
        wallet.Text = english ? $"Lv.{cat.Journal.Level}   {Tr(cat.Relationship)}   ·   Fish {h.Fish}" : $"Lv.{cat.Journal.Level}  {cat.Relationship}    ·    小鱼干 {h.Fish}";
        string day = DateTime.Now.Hour is < 6 or >= 19 ? "night" : weather?.Rain >= 60 ? "rain" : "day";
        scenery.Source = Sprite(cat.Home.Room == 0 ? day : $"room{cat.Home.Room}{day}"); cushion.Source = h.Bed == 0 && skin?.Data.Info.Furniture is { } furniture ? skin.Images[furniture] : Sprite("bed" + h.Bed);
        double[] values = [cat.Food, cat.Mood, cat.Energy, cat.Bond];
        for (int j = 0; j < meters.Count; j++) { meters[j].Value = values[j]; meters[j].ToolTip = $"{values[j]:F0} / 100"; }
    }
    void BuildHome()
    {
        meters.Clear();
        var scene = Add(home, new Grid { Background = Paper });
        Image Layer()
        {
            var layer = new Image { Stretch = Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(layer, BitmapScalingMode.NearestNeighbor); scene.Children.Add(layer); return layer;
        }
        scenery = Layer(); cushion = Layer(); roomCat = Layer(); roomCat.Source = picture.Source;
        scene.SizeChanged += (_, e) => { roomCat.Width = e.NewSize.Width * .32; roomCat.Margin = new Thickness(0, e.NewSize.Width * .11, 0, 0); };
        roomCat.Cursor = System.Windows.Input.Cursors.Hand; roomCat.MouseLeftButtonUp += (_, _) => Stroke();
        souvenir = new Image { Width = 64, Height = 64, Margin = new(16), VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Left, IsHitTestVisible = false };
        RenderOptions.SetBitmapScalingMode(souvenir, BitmapScalingMode.NearestNeighbor);
        scene.Children.Add(souvenir);
        furnishings = LayerCanvas(scene); RefreshLayout();
        var bars = Add(home, new System.Windows.Controls.Primitives.UniformGrid { Columns = 2 });
        foreach (var t in new[] { "饱腹", "心情", "精力", "好感" })
        {
            var line = Add(bars, new DockPanel()); Label(line, t);
            meters.Add(Add(line, new ProgressBar { Maximum = 100, Height = 9, Background = Brush("#F1DFC8"), BorderThickness = new(0), Foreground = t is "心情" or "好感" ? Brush("#D97557") : Brush("#358574") }));
        }
        var r = Row(home);
        Btn(r, "喂食", Feed, true);
        Btn(r, "玩耍", () => { Wake(); RecordPlay(); cat.Boredom = 0; touch = "butterfly"; });
        Btn(r, "摸摸", Stroke); Btn(r, "回桌面", () => { Outside(); panel!.Close(); Recall(); });
        wallet = Label(home, "", true); display = Label(home, "", true);
        Label(home, "每天相伴 +1，完成一轮专注 +2。拥有的物品可免费换回。");
        var more = Row(home); Btn(more, "成长 · 日记与成就", ShowJournal); Btn(more, "创意工坊", Workshop, true);
        var tools = Row(home);
        Btn(tools, english ? "Games" : "小游戏", Arcade, true); Btn(tools, english ? "Room design" : "布置房间", Design, true); Btn(tools, english ? "Mini theatre" : "小剧场", TheatreAlbum); Btn(tools, english ? "Album" : "纪念相册", Album);
        shop = Add(home, new StackPanel()); RenderShop(); UpdateHome();
    }
    void RenderShop()
    {
        shop.Children.Clear();
        var row = Row(shop);
        string[] labels = ["不佩戴", "蝴蝶结", "铃铛", "眼镜", "鸭帽", "睡帽", "圣诞帽", "背包", "魔法师", "暖橘窝", "薄荷花架", "星光帐篷"];
        for (int i = 0; i < labels.Length; i++)
        {
            int id = i; var h = cat.Home;
            if (i == 9) { Label(shop, "家具", true); row = Row(shop); }
            Btn(row, labels[i] + (h.Own.Contains(i) ? "" : $" · {House.Cost(i)}"), () =>
            {
                if (!cat.Home.Equip(id)) { Say("小鱼干还不够，先来一轮专注吧。"); return; }
                Save(); frame = -1; Draw(); roomCat.Source = picture.Source;
                RenderShop(); UpdateHome();
            }, i == h.Costume || i == 9 + h.Bed);
        }
    }
}
