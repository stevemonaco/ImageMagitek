using System;
using System.IO;
using System.Linq;
using ImageMagitek.Colors;
using Xunit;

namespace ImageMagitek.UnitTests.ImageTests;

public sealed class PngFileAdapterTests : IDisposable
{
    private readonly PngFileAdapter _adapter = new();
    private readonly string _path = TestPaths.CreateTempPath(".png");

    public void Dispose()
    {
        if (File.Exists(_path))
            File.Delete(_path);
    }

    [Theory]
    [MemberData(nameof(PngSuite.Valid), MemberType = typeof(PngSuite))]
    public void LoadImage_PngSuite_DecodesEveryValidFile(string name)
    {
        var header = PngSuite.ReadHeader(name);

        var image = _adapter.LoadImage(PngSuite.PathOf(name)).AsSuccess.Result;

        Assert.Equal((header.Width, header.Height), (image.Width, image.Height));
        Assert.Equal(header.Width * header.Height, image.Pixels.Length);
    }

    [Theory]
    [MemberData(nameof(PngSuite.InterlacedWithCounterpart), MemberType = typeof(PngSuite))]
    public void LoadImage_Interlaced_MatchesNonInterlaced(string name)
    {
        var interlaced = _adapter.LoadImage(PngSuite.PathOf(name)).AsSuccess.Result;
        var plain = _adapter.LoadImage(PngSuite.PathOf(PngSuite.NonInterlacedName(name))).AsSuccess.Result;

        Assert.Equal(plain.Pixels.Select(x => x.Color), interlaced.Pixels.Select(x => x.Color));
    }

    [Theory]
    [MemberData(nameof(PngSuite.Corrupt), MemberType = typeof(PngSuite))]
    public void LoadImage_CorruptPngSuite_FailsNamingPath(string name)
    {
        var path = PngSuite.PathOf(name);

        var result = _adapter.LoadImage(path);

        Assert.Contains(path, result.AsError.Reason);
    }

    [Fact]
    public void LoadImage_NotPng_FailsNamingPath()
    {
        File.WriteAllBytes(_path, [(byte)'B', (byte)'M', 0, 0, 0, 0, 0, 0, 0, 0]);

        var result = _adapter.LoadImage(_path);

        Assert.Contains(_path, result.AsError.Reason);
    }

    [Fact]
    public void LoadImage_PalettedWithOtherExtension_CarriesIndices()
    {
        var path = Path.ChangeExtension(_path, ".img");
        File.Copy(PngSuite.PathOf("basn3p04.png"), path);

        try
        {
            var image = _adapter.LoadImage(path).AsSuccess.Result;

            Assert.NotNull(image.Indices);
            Assert.Equal(image.Pixels.Select(x => x.Color), image.Indices.Select(i => image.Palette![i].Color));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void SaveImageThenLoad_Rgba_RoundTripsEveryChannel()
    {
        var pixels = Enumerable.Range(0, 5 * 3).Select(i => new ColorRgba32((byte)(i * 17), (byte)(255 - i), (byte)(i * 3), (byte)(i * 16))).ToArray();

        _adapter.SaveImage(pixels, 5, 3, _path);
        var image = _adapter.LoadImage(_path).AsSuccess.Result;

        Assert.Equal((5, 3), (image.Width, image.Height));
        Assert.Equal(pixels.Select(x => x.Color), image.Pixels.Select(x => x.Color));
        Assert.Null(image.Indices);
    }
}
