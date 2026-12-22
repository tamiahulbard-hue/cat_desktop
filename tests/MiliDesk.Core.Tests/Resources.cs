using System.Buffers.Binary;
using MiliDesk.Core;
namespace MiliDesk.Tests;

public class Resources
{
    [Fact]
    public void ValidateEveryPose()
    {
        var all = ActionSet.Load(Path.Combine(ArtTests.Cats, "actions.json"));
        Assert.Equal(154, all.Count); Assert.Equal(1661, all.Values.Sum(a => a.Frames.Length));
        foreach (var sound in new[] { "bell", "eat", "land", "pet" }) Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(Path.Combine(ArtTests.Cats, "../../audio", sound + ".wav")), 0, 4));
        foreach (var (name, a) in all)
        {
            int n = a.Frames.Length;
            Assert.Equal(n, a.DurationMs.Length);
            Assert.Equal(n, a.Heads.Length);
            Assert.Equal(n, a.Paws.Length);
            Assert.Equal(new[] { 48, 88 }, a.Feet);
            Assert.Contains(a.Next, all.Keys);
            Assert.All(a.DurationMs, t => Assert.InRange(t, 30, 700));
            var seen = new HashSet<string>();
            foreach (var head in a.Heads)
            {
                Assert.InRange(head[0], 0, 96 - head[2]);
                Assert.InRange(head[1], 0, 96 - head[3]);
            }
            foreach (var file in a.Frames)
            {
                Assert.Equal(file, Path.GetFileName(file));
                var bytes = File.ReadAllBytes(Path.Combine(ArtTests.Cats, file));
                Assert.Equal(96, BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16)));
                Assert.Equal(96, BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20)));
                Assert.Equal(6, bytes[25]);
                seen.Add(Convert.ToBase64String(bytes));
            }
            Assert.True(seen.Count == n, name);
            Assert.Equal(name is "idle" or "walk" or "sleep" or "climb" or "fall" or "lift" or "read" or "look", a.Loop);
        }
    }
}
