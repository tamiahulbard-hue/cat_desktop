using MiliDesk.Core;

namespace MiliDesk.Tests;

public class GifTests
{
    // Single pixel with a two-color global palette.
    static readonly byte[] header = [.. "GIF87a"u8, 1, 0, 1, 0, 128, 0, 0, 0, 0, 0, 255, 255, 255];
    static readonly byte[] frame = [44, 0, 0, 0, 0, 1, 0, 1, 0, 0, 2, 2, 68, 1, 0];
    [Fact]
    public void AddsOrCorrectsDelaysWithoutTouchingCommentOrImageData()
    {
        byte[] comment = [33, 254, 4, 33, 249, 4, 0, 0];
        byte[] source = [.. header, .. comment, .. frame, 33, 249, 4, 5, 0, 0, 1, 0, .. frame, 59];
        var bytes = GifTiming.Apply(source, 2);
        byte[] expected = [.. "GIF89a"u8, .. header[6..], .. comment, 33, 249, 4, 0, 20, 0, 0, 0, .. frame, 33, 249, 4, 5, 20, 0, 1, 0, .. frame, 59];
        Assert.Equal(expected, bytes);
        Assert.Equal(bytes, GifTiming.Apply(bytes, 2));
        Assert.Equal(600, 30 * GifTiming.Delay);
    }
    [Fact]
    public void RefusesTruncatedBlocksAndMissingFrames()
    {
        byte[] source = [.. header, .. frame, 59];
        for (var i = 0; i < source.Length; i++)
            Assert.Throws<InvalidDataException>(() => GifTiming.Apply(source[..i], 1));
        Assert.Throws<InvalidDataException>(() => GifTiming.Apply(source, 2));
        Assert.Throws<InvalidDataException>(() => GifTiming.Apply([.. header, 33, 249, 5, .. frame, 59], 1));
    }
}
