using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using MiliDesk.Windows;
using MiliDesk.Core;
using MiliDesk.Infrastructure;
namespace MiliDesk.App;

public sealed partial class Pet
{
    Image? motes;
    Window? air;
    double nextFx, clearUntil, footprintTime = -100;
    int airBeat = -1;
    double footprintX;
    string? airScreen;
    Season localSeason;
    Effect? festival;
    DateOnly eventDay;
    void ClearAir()
    {
        air?.Close(); air = null; motes = null; airScreen = null; nextFx = 0; footprintTime = -100;
    }
    void AirSettings()
    {
        var p = prefs.Landscape;
        Label(settings, english ? "Desktop seasons" : "桌面四季", true);
        Check(settings, english ? "Show seasonal effects" : "开启环境特效", p.Enabled, v => { p.Enabled = v; ClearAir(); Save(); });
        Label(settings, english ? "Automatic uses your clock and fresh weather cache. Other scenes are simulated." : "自动使用本地月份与已有的有效天气缓存。手动选择为模拟场景，不会查询天气。");
        var scene = Add(settings, new ComboBox { ItemsSource = english ? new[] { "Automatic", "Spring", "Summer", "Autumn", "Winter", "Rain", "Puddle" } : new[] { "自动", "模拟春天", "模拟夏天", "模拟秋天", "模拟冬天", "模拟下雨", "模拟雨后" }, SelectedIndex = (int)p.Scene });
        scene.SelectionChanged += (_, _) => { if (scene.SelectedIndex < 0) return; p.Scene = (Season)scene.SelectedIndex; ClearAir(); Save(); };
        Check(settings, english ? "Low power · static, no reactions" : "低性能模式 · 单个静态图标，停止追逐", p.Lite, v => { p.Lite = v; ClearAir(); Save(); });
        Check(settings, english ? "Seasonal events" : "节日活动", p.Holidays, v => { p.Holidays = v; eventDay = default; ClearAir(); Save(); });
        var row = Row(settings);
        var date = Add(row, new DatePicker { SelectedDate = DateTime.Today, Width = 148 });
        var pick = Add(row, new ComboBox { ItemsSource = english ? new[] { "Lantern", "Mooncake", "Pumpkin", "Stocking", "Reset" } : new[] { "春节灯笼", "中秋月饼", "万圣节南瓜", "圣诞袜", "恢复自动" }, SelectedIndex = 0 });
        Btn(row, english ? "Set date" : "设置指定日期", () =>
        {
            if (date.SelectedDate is not { } selected) return;
            var day = DateOnly.FromDateTime(selected);
            if (pick.SelectedIndex == 4) p.Calendar.Remove(day); else p.Calendar[day] = MiliDesk.Core.Effect.Lantern + pick.SelectedIndex;
            eventDay = default; ClearAir(); Save(); Say(english ? "Calendar saved" : "节日设置已保存");
        });
        Btn(settings, english ? "Clear for ten minutes" : "清场十分钟", PauseAir);
    }
    void PauseAir() { clearUntil = clock.Seconds + 600; ClearAir(); }
    void UpdateAir()
    {
        var p = prefs.Landscape;
        var t = clock.Seconds;
        if (prefs.Work.Working || Traveling || !p.Enabled || prefs.Still || Silent || !auto || focus || paused || inside || drag || wand || motion.NoSpace ||
            onboarding != null || t < clearUntil) { if (air != null) ClearAir(); return; }
        if (t < nextFx) return;
        nextFx = t + (p.Lite ? 1 : .15);
        var s = desktop.Nearest(motion.X, motion.Y);
        if (airScreen != s.Id) { ClearAir(); airScreen = s.Id; }
        var local = clock.UtcNow.ToLocalTime();
        var day = DateOnly.FromDateTime(local.Date);
        if (day != eventDay) { eventDay = day; festival = p.Holiday(day); }
        var city = prefs.City;
        localSeason = p.Resolve(local, weather, city, city == null || weather?.City != city ? null : Forecast.LocalDay(city, local));
        int beat = (int)(t / 18);
        var fx = Landscape.Pick(localSeason, local.Hour, beat, p.Scene == Season.Automatic ? festival : null);
        int n = p.Lite ? 0 : (int)(t * 5) % 4;
        int r = (int)(s.Dpi * 22);
        var w = s.Work;
        double x = motion.X + (motion.Left ? -1 : 1) * scale * 26, y = motion.Y - scale * 30;
        if (fx is MiliDesk.Core.Effect.Puddle or MiliDesk.Core.Effect.Sprout) y = motion.Y - r;
        if (fx == MiliDesk.Core.Effect.Umbrella) { x = motion.X; y = motion.Y - scale * 42; }
        if (!p.Lite)
        {
            if (fx is MiliDesk.Core.Effect.Butterfly or MiliDesk.Core.Effect.Glow) { x += Math.Cos(t * 2) * r; y += Math.Sin(t * 3) * r * .7; }
            if (fx is MiliDesk.Core.Effect.Leaf or MiliDesk.Core.Effect.Snow) { x += Math.Sin(t * 3) * r; y = motion.Y - r - (1 - t % 3 / 3) * scale * 44; }
            if (localSeason == Season.Winter && motion.Walking && t - footprintTime > 1)
            { footprintX = motion.X; footprintTime = t; }
            if (localSeason == Season.Winter && t - footprintTime < 1)
            { n = (int)((t - footprintTime) * 4); fx = MiliDesk.Core.Effect.Print; x = footprintX; y = motion.Y - 5; r /= 2; }
            if (beat != airBeat && fx != MiliDesk.Core.Effect.Print && touch == null && !motion.Moving && !motion.Interacting && motion.Scene == null && cat.Life.Current?.Aim != Aim.Rest)
            {
                airBeat = beat; touch = Landscape.Response(fx, beat);
                if (fx == MiliDesk.Core.Effect.Puddle || fx == MiliDesk.Core.Effect.Glow)
                {
                    motion.Target = motion.X + (fx == MiliDesk.Core.Effect.Puddle ? -1 : 1) * (x - motion.X);
                    motion.Left = motion.Target < motion.X;
                    motion.Walking = true; motion.Following = motion.Wrap = false;
                    // Movement uses the normal walk step and work-area limits.
                    if (fx == MiliDesk.Core.Effect.Glow || touch == "sidestep") { motion.Pose = touch!; motion.Hold = .4; motion.Age = 0; touch = null; }
                }
            }
        }
        int leftFx = Math.Clamp((int)x - r, w.L, Math.Max(w.L, w.R - 2 * r));
        int topFx = Math.Clamp((int)y - r, w.T, Math.Max(w.T, w.B - 2 * r));
        if (prefs.KeepClear is { } z && leftFx < z.R && leftFx + 2 * r > z.L && topFx < z.B && topFx + 2 * r > z.T) { air?.Hide(); return; }
        motes ??= new Image();
        motes.Source = Sprite($"fx{fx}{n}");
        air ??= Float(motes, true);
        if (!air.IsVisible) air.Show();
        Native.Place(new WindowInteropHelper(air).Handle, leftFx, topFx, r * 2);
    }
}
