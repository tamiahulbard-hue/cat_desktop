using System.Windows.Controls;
using MiliDesk.Core;
namespace MiliDesk.App;

public sealed partial class Pet
{
    readonly IRandomSource choices = new Seeded(Random.Shared.Next());
    TextBlock? dailyIntent;
    Intention? NextAim(Care pet, Motion state, bool main, string? direct, ref double next)
    {
        var brain = pet.Life;
        bool frozen = prefs.Work.Working || desktop.Locked || desktop.Full || hidden || inside || !auto || paused || onboarding != null ||
            state.NoSpace || drag || wand || direct != null || state.Interacting || state.Side != 0;
        if (frozen) { brain.Cancel(); next = 0; return null; }
        double now = clock.Seconds;
        var prior = brain.Current;
        var toy = main && !carrying ? prop?.Kind : null;
        if (now < next && (prior?.Aim == Aim.Focus) == (focus && !night) && (prior?.Action == "sleep") == night && (prior?.Toy == null || prior.Toy == toy)) return null;
        next = now + 1;
        if (state.Moving && !focus && !night) return null;
        var screen = desktop.Nearest(state.X, state.Y);
        var space = (state.Anchor?.Area.Width ?? screen.Work.Width) > 60 * PetEngine.Pixels(screen, size);
        var intent = brain.Decide(pet, new(DateTime.Now.Hour, space, buddies.Count > 0, toy, night, focus), now, choices);
        return intent == prior ? null : intent;
    }
    double nextAim;
    void ShowAim()
    {
        if (panel == null || dailyIntent == null) return;
        string reason = cat.Life.Current?.Describe(english) ?? (english ? "Taking a moment" : "自在歇一会儿");
        dailyIntent.Text = reason + "\n" + (english ? $"Excitement {cat.Excitement:F0}   Social {cat.SocialNeed:F0}   Fatigue {cat.Fatigue:F0}" : $"兴奋 {cat.Excitement:F0}   社交需求 {cat.SocialNeed:F0}   疲劳 {cat.Fatigue:F0}");
    }
}
