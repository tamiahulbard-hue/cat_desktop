using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MiliDesk.Core;
namespace MiliDesk.App;

public sealed partial class Pet
{
    bool Traveling => prefs.Trips.Away(prefs.Family.Active, clock.UtcNow);
    string Destination(int id) => english ? Route.All[id].English : Route.All[id].Name;
    Action? refreshTrip;
    void TickTravel(DateTimeOffset now, Session? completed)
    {
        var trips = prefs.Trips;
        if (trips.Arrive(now, completed) is { } card)
        {
            if (card.Trip.Members.Length > 1) foreach (var id in card.Trip.Members)
                (id == prefs.Family.Active ? cat : prefs.Family.Others[id].Pet).Journal.Mark("第一次结伴探险", DateOnly.FromDateTime(now.ToLocalTime().Date));
            Save(); RebuildBuddies(); refreshTrip?.Invoke();
            if (!Silent && !focus && !paused) { if (card.Trip.Members.Contains(prefs.Family.Active)) touch = "gift"; Say(english ? "Postcard in Expeditions!" : "收到一张旅行明信片！"); }
        }
        if (!prefs.Work.Working && trips.AutoWalk && trips.Current == null && now - trips.LastWalk >= TimeSpan.FromDays(1) && !Silent && auto && !paused &&
            !focus && panel == null && onboarding == null && !drag && desktop.Idle > 900 && show == null && refreshTrip == null)
            LaunchTrip([prefs.Family.Active], 0, 0, false);
    }
    void LaunchTrip(int[] ids, int route, int bag, bool withFocus)
    {
        if (!prefs.Trips.Depart(prefs.Family, ids, route, bag, clock.UtcNow, choices.Next(0, 1000000), withFocus)) return;
        Cut(); ClearAir(); EndMeet();
        if (!Silent && !paused && !focus)
        {
            if (ids.Contains(prefs.Family.Active)) touch = "wave";
            foreach (var b in buddies.Where(b => ids.Contains(b.Id))) b.Touch = "wave";
        }
        Save(); refreshTrip?.Invoke();
    }
    void ComeBack(Guid id)
    {
        if (!prefs.Trips.Recall(id)) return;
        Save(); RebuildBuddies(); refreshTrip?.Invoke();
        if (!Silent && !focus) touch = "wave";
    }
    void TravelMenu()
    {
        if (refreshTrip != null) return;
        var t = prefs.Trips; var f = prefs.Family;
        var p = new StackPanel { Margin = new(16) };
        var w = Sheet(english ? "Expeditions" : "外出探险", p, 480);
        void Render()
        {
            p.Children.Clear();
            if (t.Current is { } trip)
            {
                Label(p, $"{Destination(trip.Route)}   ·   {string.Join(" + ", trip.Members.Select(PetName))}", true);
                Add(p, new Image { Source = Sprite("map" + trip.Route), Height = 220 });
                Label(p, (english ? "Due " : "预计返回 ") + trip.Due.ToLocalTime().ToString("g") + (trip.Focus ? (english ? " · or after focus" : " · 专注完成也可提前返回") : ""));
                Btn(p, english ? "Recall now · no reward" : "立即召回 · 不发奖励", () => ComeBack(trip.Id), true);
            }
            else
            {
                var map = Add(p, new Image { Height = 216 });
                var places = Add(p, new ComboBox { ItemsSource = Enumerable.Range(0, Route.All.Length).Select(Destination).ToArray(), SelectedIndex = 0 });
                var desc = Label(p, "");
                void SelectRoute()
                {
                    int i = places.SelectedIndex;
                    var route = Route.All[i]; map.Source = Sprite("map" + i);
                    desc.Text = english ? $"{route.Minutes} min · one of {route.Translation}" : $"{route.Minutes} 分钟 · 随机带回一种 · {route.Items}";
                }
                places.SelectionChanged += (_, _) => SelectRoute(); SelectRoute();
                var roster = f.Members().ToArray();
                var names = roster.Select(i => $"{PetName(i)} #{i}").ToArray();
                var crew = Row(p);
                var lead = Add(crew, new ComboBox { ItemsSource = names, SelectedIndex = Array.IndexOf(roster, f.Active) });
                var buddy = Add(crew, new ComboBox { ItemsSource = names.Prepend(english ? "Solo" : "独自出发").ToArray(), SelectedIndex = 0 });
                var bag = Add(p, new ComboBox { ItemsSource = english ? new[] { "Day bag · 1 item", "Large bag · 2 matching items" } : new[] { "随身包 · 带回一件", "双层包 · 同款两件" }, SelectedIndex = 0 });
                bool early = false;
                Check(p, english ? "Also return on the next focus completion" : "也可在下一轮专注完成时返回", false, x => early = x);
                Label(p, english ? "Recall from the tray at any time. Early recall gives no rewards." : "旅途中伙伴离开桌面。在托盘右键可随时召回，提前召回不发奖励。");
                Btn(p, english ? "Set off" : "出发", () =>
                {
                    int id = roster[lead.SelectedIndex];
                    int[] ids = buddy.SelectedIndex == 0 ? [id] : [id, roster[buddy.SelectedIndex - 1]];
                    if (ids.Distinct().Count() != ids.Length) { desc.Text = english ? "Choose two different pets." : "请选择两位不同的伙伴。"; return; }
                    LaunchTrip(ids, places.SelectedIndex, bag.SelectedIndex, early);
                }, true);
            }
            Check(p, english ? "Daily forest walk after 15 minutes idle" : "每天空闲 15 分钟后允许主宠自动去森林散步一次", t.AutoWalk, v => { t.AutoWalk = v; Save(); });
            Label(p, english ? "Collection · display in Room" : "收藏 · 点击在家园展示", true);
            var row = Row(p);
            foreach (var (key, qty) in t.Inventory.OrderBy(x => x.Key))
            {
                Btn(row, $"{Route.All[key / 10].Item(key % 10, english)} ×{qty}", () =>
                {
                    t.Display = t.Display == key ? null : key;
                    if (key == 22 || key == 52) { int item = key == 22 ? 2 : 8; cat.Home.Own.Add(item); cat.Home.Equip(item); frame = -1; }
                    if (key == 31) Spawn(ToyKind.Teddy);
                    Save(); if (panel != null) UpdateHome(); Render();
                }, key == t.Display);
            }
            Label(p, english ? "Postcards" : "旅行明信片", true);
            foreach (var card in t.Cards.AsEnumerable().Reverse().Take(30))
            {
                var tripInfo = card.Trip; var route = Route.All[tripInfo.Route];
                var postcard = Add(p, new Grid { Width = 270, Height = 163 });
                postcard.Children.Add(new Image { Source = Sprite("map" + tripInfo.Route) });
                postcard.Children.Add(new Image { Source = Sprite("find" + (10 * tripInfo.Route + card.Item)), Height = 50, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new(5) });
                Label(p, $"{card.Time.ToLocalTime():g}  ·  {string.Join(" + ", tripInfo.Members.Select(PetName))}  ·  {route.Item(card.Item, english)} ×{tripInfo.Bag + 1}", true);
                Label(p, english ? route.Entry : route.Note);
            }
            Btn(p, english ? "Close" : "返回", w.Close);
        }
        RenderOptions.SetBitmapScalingMode(p, BitmapScalingMode.NearestNeighbor);
        refreshTrip = Render;
        try { Render(); if (smoke) w.Loaded += (_, _) => w.Close(); w.ShowDialog(); }
        finally { refreshTrip = null; }
    }
}
