using MiliDesk.Core;
namespace MiliDesk.Tests;

public class Boundaries
{
    [Fact]
    public void OfflineOnly()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../"));
        foreach (var dir in Directory.GetDirectories(Path.Combine(root, "src")))
        {
            foreach (var file in Directory.GetFiles(dir, "*.cs"))
            {
                string text = File.ReadAllText(file);
                foreach (var marker in new[] { "HttpClient", "WebRequest", "System.Speech", "System.Net.", "Clipboard.", "CopyFromScreen", "GetWindowText", "HttpWebRequest", "WebClient", "GetAsyncKeyState", "WebSocket", "SpeechSynthesizer", "System.Net.Http", "Microsoft.Data.Sqlite" }) Assert.DoesNotContain(marker, text);
            }
        }
        var assets = Directory.GetFiles(Path.Combine(root, "assets"), "*", SearchOption.AllDirectories);
        Assert.Equal(12, assets.Count(a => a.EndsWith(".zip"))); Assert.DoesNotContain(assets, a => a.EndsWith(".milipack"));
    }
    [Fact]
    public void AtMostThree()
    {
        Profile p = new();
        Assert.False(p.Rest(0)); Assert.True(p.Change(1, 1)); Assert.True(p.Change(2, 2)); Assert.False(p.Change(3, 3));
        p.Validate(); Assert.False(p.Change(0, 12));
    }
}
