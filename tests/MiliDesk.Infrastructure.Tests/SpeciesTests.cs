using MiliDesk.Infrastructure;
using MiliDesk.Core;
namespace MiliDesk.Tests;

public class SpeciesTests
{
    [Theory]
    [MemberData(nameof(ProfileTests.Kinds), MemberType = typeof(ProfileTests))]
    public void DesktopCoverage(int kind)
    {
        using var a = new Atlas(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../")), kind);
        string[] required = "idle blink lift fall jump climb land turn vault walk look eat listen pet nuzzle rub stretch wave tailtap belly startle pout hug groom share bow slide hang balance shake chase sidestep sleep dream".Split(' ');
        foreach (var id in required.Concat(Scenes.Steps.Values.SelectMany(s => s)))
            Assert.True(a.Clips.ContainsKey(id), kind + " / " + id);
        var pet = Care.Create(kind); string special = pet.Activity(94, false, 10);
        Assert.Equal(kind == 0 ? "knead" : "signature", special);
        var frames = a.Clips[special].Frames;
        var seen = new HashSet<string>();
        foreach (var name in frames)
        {
            using var f = a.Read(name);
            seen.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(f)));
        }
        Assert.True(seen.Count >= 3, kind + " special");
    }
}
