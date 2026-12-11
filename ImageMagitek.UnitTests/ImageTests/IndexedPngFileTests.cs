using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using ImageMagitek.Colors;
using StbImageSharp;
using Xunit;

namespace ImageMagitek.UnitTests.ImageTests;

public sealed class IndexedPngFileTests : IDisposable
{
    private readonly string _path = TestPaths.CreateTempPath(".png");

    public void Dispose()
    {
        if (File.Exists(_path))
            File.Delete(_path);
    }

    private static readonly ColorRgba32[] _duplicatePalette =
    [
        new(0, 0, 0, 0),
        new(255, 0, 0, 255),
        new(0, 0, 0, 255),
        new(255, 0, 0, 255),
    ];

    [Fact]
    public void WriteThenRead_DuplicatePaletteColors_PreservesIndices()
    {
        var indices = Enumerable.Range(0, 7 * 5).Select(i => (byte)(i % 4)).ToArray();

        IndexedPngFile.Write(_path, indices, 7, 5, _duplicatePalette);

        Assert.True(IndexedPngFile.TryRead(_path, out var readIndices, out var palette));
        Assert.Equal(indices, readIndices);
        Assert.Equal(_duplicatePalette.Select(x => x.Color), palette.Select(x => x.Color));
    }

    [Fact]
    public void Write_StbImageLoadsExpectedColors()
    {
        var indices = Enumerable.Range(0, 7 * 5).Select(i => (byte)(i % 4)).ToArray();

        IndexedPngFile.Write(_path, indices, 7, 5, _duplicatePalette);

        var image = ImageResult.FromMemory(File.ReadAllBytes(_path), ColorComponents.RedGreenBlueAlpha);
        Assert.Equal((7, 5), (image.Width, image.Height));
        Assert.Equal(indices.Select(i => _duplicatePalette[i].Color), MemoryMarshal.Cast<byte, ColorRgba32>(image.Data).ToArray().Select(x => x.Color));
    }

    [Theory]
    [MemberData(nameof(PngSuite.Paletted), MemberType = typeof(PngSuite))]
    public void TryRead_PngSuitePaletted_MatchesStbColors(string name)
    {
        var path = PngSuite.PathOf(name);
        var read = IndexedPngFile.TryRead(path, out var indices, out var palette);

        if (PngSuite.ReadHeader(name).Interlaced)
        {
            Assert.False(read);
            return;
        }

        Assert.True(read);
        var expected = ImageResult.FromMemory(File.ReadAllBytes(path), ColorComponents.RedGreenBlueAlpha);
        Assert.Equal(MemoryMarshal.Cast<byte, ColorRgba32>(expected.Data).ToArray().Select(x => x.Color), indices.Select(i => palette[i].Color));
    }

    [Theory]
    [InlineData("basn0g08.png")]
    [InlineData("basn2c08.png")]
    [InlineData("basn4a08.png")]
    [InlineData("basn6a08.png")]
    [InlineData("basn6a16.png")]
    public void TryRead_NotPaletted_ReturnsFalse(string name) =>
        Assert.False(IndexedPngFile.TryRead(PngSuite.PathOf(name), out _, out _));

    [Theory]
    [MemberData(nameof(PngSuite.Corrupt), MemberType = typeof(PngSuite))]
    public void TryRead_CorruptPngSuite_ReturnsFalse(string name) =>
        Assert.False(IndexedPngFile.TryRead(PngSuite.PathOf(name), out _, out _));
}
