using System;
using System.Drawing;
using System.Linq;
using ImageMagitek.Codec;
using ImageMagitek.Colors;
using ImageMagitek.Image;
using ImageMagitek.UnitTests.Fixtures;
using ImageMagitek.UnitTests.TestFactories;
using Xunit;

namespace ImageMagitek.UnitTests;

public class ImageCopierTests
{
    private const string NoSuitableMethod = "Image cannot be copied as no suitable copy method was found";

    private static readonly Palette _palette = ArrangerTestFactory.CreatePalette(
        Enumerable.Range(0, 16).Select(i => new ColorRgba32((byte)(i * 16), (byte)(255 - i * 16), (byte)(i * 8), 255)).ToArray());

    private static readonly Palette _reversedPalette = ArrangerTestFactory.CreatePalette(
        Enumerable.Range(0, 16).Select(i => _palette[15 - i]).ToArray());

    private static IndexedImage CreateImage(string codecName, byte fill, int elemsX = 1, Palette? palette = null)
    {
        var arranger = ArrangerTestFactory.CreateArranger(PixelColorType.Indexed, elemsX, 1,
            (_, _) => CodecTestHelpers.CreateCodec(CodecFixture.Shared.CodecFactory, codecName, 8, 8, palette ?? _palette));
        var image = new IndexedImage(arranger);
        Array.Fill(image.Image, fill);
        return image;
    }

    private static DirectImage CreateDirectImage(int elemsX = 1) =>
        new(ArrangerTestFactory.CreateArranger(PixelColorType.Direct, elemsX, 1, (_, _) => new Rgba32TiledCodec(8, 8)));

    private static MagitekResult Copy(object source, object dest, Point sourceStart, Point destStart, int width, int height,
        params PixelRemapOperation[] operations) => (source, dest) switch
        {
            (IndexedImage s, IndexedImage d) => ImageCopier.CopyPixels(s, d, sourceStart, destStart, width, height, operations),
            (IndexedImage s, DirectImage d) => ImageCopier.CopyPixels(s, d, sourceStart, destStart, width, height),
            (DirectImage s, IndexedImage d) => ImageCopier.CopyPixels(s, d, sourceStart, destStart, width, height, operations),
            (DirectImage s, DirectImage d) => ImageCopier.CopyPixels(s, d, sourceStart, destStart, width, height),
            _ => throw new ArgumentException("Unsupported image pair")
        };

    [Fact]
    public void CopyPixels_ExactIndex_IndexAboveDestDepth_Fails()
    {
        var source = CreateImage("SNES 4bpp", 15);
        var dest = CreateImage("SNES 2bpp", 0);

        var result = ImageCopier.CopyPixels(source, dest, Point.Empty, Point.Empty, 8, 8, PixelRemapOperation.RemapByExactIndex);

        Assert.True(result.HasFailed);
        Assert.All(dest.Image, x => Assert.Equal(0, x));
    }

    [Fact]
    public void CopyPixels_ExactIndexThenColors_IndexAboveDestDepth_UsesColors()
    {
        var source = CreateImage("SNES 4bpp", 2);
        source.Image[0] = 15;
        var dest = CreateImage("SNES 2bpp", 0);

        var palette = ArrangerTestFactory.CreatePalette(_palette.GetNativeColor(0), _palette.GetNativeColor(2), _palette.GetNativeColor(15), _palette.GetNativeColor(3));
        foreach (var element in dest.Arranger.EnumerateElements().OfType<ArrangerElement>())
            ((IIndexedCodec)element.Codec).Palette = palette;

        var result = ImageCopier.CopyPixels(source, dest, Point.Empty, Point.Empty, 8, 8,
            PixelRemapOperation.RemapByExactIndex, PixelRemapOperation.RemapByExactPaletteColors);

        Assert.False(result.HasFailed);
        Assert.Equal(2, dest.Image[0]);
        Assert.All(dest.Image.Skip(1), x => Assert.Equal(1, x));
    }

    [Fact]
    public void CopyPixels_ExactIndex_DestHoldsHighIndex_Succeeds()
    {
        var source = CreateImage("SNES 2bpp", 3);
        var dest = CreateImage("SNES 4bpp", 9);

        var result = ImageCopier.CopyPixels(source, dest, Point.Empty, Point.Empty, 8, 8, PixelRemapOperation.RemapByExactIndex);

        Assert.False(result.HasFailed);
        Assert.All(dest.Image, x => Assert.Equal(3, x));
    }

    [Fact]
    public void CopyPixels_IndexedPixelCopy_PastesWholeCopyAtDestStart()
    {
        var source = CreateImage("SNES 4bpp", 0, 2);
        for (int i = 0; i < source.Image.Length; i++)
            source.Image[i] = (byte)(i % 16);
        source.SaveImage();
        var copy = source.Arranger.CopyPixelsIndexed(3, 2, 6, 4);
        var dest = CreateImage("SNES 4bpp", 0, 2);

        var result = ImageCopier.CopyPixels(copy, dest, new Point(9, 3), PixelRemapOperation.RemapByExactIndex);

        Assert.True(result.HasSucceeded);
        for (int y = 0; y < dest.Height; y++)
        {
            for (int x = 0; x < dest.Width; x++)
            {
                var inPaste = x >= 9 && x < 15 && y >= 3 && y < 7;
                Assert.Equal(inPaste ? source.GetPixel(x - 6, y - 1) : 0, dest.GetPixel(x, y));
            }
        }
    }

    [Fact]
    public void CopyPixels_ExactPaletteColors_WritesDestPaletteIndexOfEachColor()
    {
        var source = CreateImage("SNES 4bpp", 0);
        for (int i = 0; i < source.Image.Length; i++)
            source.Image[i] = (byte)(i % 16);
        var dest = CreateImage("SNES 4bpp", 0, palette: _reversedPalette);

        var result = ImageCopier.CopyPixels(source, dest, Point.Empty, Point.Empty, 8, 8, PixelRemapOperation.RemapByExactPaletteColors);

        Assert.True(result.HasSucceeded);
        Assert.Equal(source.Image.Select(x => (byte)(15 - x)), dest.Image);
    }

    [Theory]
    [InlineData(PixelRemapOperation.RemapByExactIndex, PixelRemapOperation.RemapByExactPaletteColors, 3)]
    [InlineData(PixelRemapOperation.RemapByExactPaletteColors, PixelRemapOperation.RemapByExactIndex, 12)]
    public void CopyPixels_BothOperationsPass_AppliesFirstRequested(PixelRemapOperation first, PixelRemapOperation second, byte expected)
    {
        var source = CreateImage("SNES 4bpp", 3);
        var dest = CreateImage("SNES 4bpp", 0, palette: _reversedPalette);

        var result = ImageCopier.CopyPixels(source, dest, Point.Empty, Point.Empty, 8, 8, first, second);

        Assert.True(result.HasSucceeded);
        Assert.All(dest.Image, x => Assert.Equal(expected, x));
    }

    [Fact]
    public void CopyPixels_NoOperationPasses_FailsWithoutChange()
    {
        var source = CreateImage("SNES 4bpp", 15);
        var dest = CreateImage("SNES 2bpp", 1, palette: TestImageGenerator.CreateDistinctPalette(4));

        var both = ImageCopier.CopyPixels(source, dest, Point.Empty, Point.Empty, 8, 8,
            PixelRemapOperation.RemapByExactIndex, PixelRemapOperation.RemapByExactPaletteColors);
        var none = ImageCopier.CopyPixels(source, dest, Point.Empty, Point.Empty, 8, 8);

        Assert.Equal(NoSuitableMethod, both.AsError.Reason);
        Assert.Equal(NoSuitableMethod, none.AsError.Reason);
        Assert.All(dest.Image, x => Assert.Equal(1, x));
    }

    [Theory]
    [InlineData(1, 0, 0, 0, 8, 1)]
    [InlineData(0, 1, 0, 0, 1, 8)]
    [InlineData(0, 0, 1, 0, 8, 1)]
    [InlineData(0, 0, 0, 1, 1, 8)]
    public void CopyPixels_Overrun_FailsWithoutChange(int sourceX, int sourceY, int destX, int destY, int width, int height)
    {
        var source = CreateImage("SNES 4bpp", 3);
        var dest = CreateImage("SNES 4bpp", 0);

        var result = ImageCopier.CopyPixels(source, dest, new Point(sourceX, sourceY), new Point(destX, destY), width, height,
            PixelRemapOperation.RemapByExactIndex);

        Assert.True(result.HasFailed);
        Assert.All(dest.Image, x => Assert.Equal(0, x));
    }

    [Theory]
    [InlineData(PixelColorType.Indexed, PixelColorType.Indexed, true)]
    [InlineData(PixelColorType.Indexed, PixelColorType.Indexed, false)]
    [InlineData(PixelColorType.Indexed, PixelColorType.Direct, true)]
    [InlineData(PixelColorType.Indexed, PixelColorType.Direct, false)]
    [InlineData(PixelColorType.Direct, PixelColorType.Indexed, true)]
    [InlineData(PixelColorType.Direct, PixelColorType.Indexed, false)]
    [InlineData(PixelColorType.Direct, PixelColorType.Direct, true)]
    [InlineData(PixelColorType.Direct, PixelColorType.Direct, false)]
    public void CopyPixels_RegionTouchesBlankElement_Fails(PixelColorType sourceType, PixelColorType destType, bool blankSource)
    {
        object source = sourceType == PixelColorType.Indexed ? CreateImage("SNES 4bpp", 0, 2) : CreateDirectImage(2);
        object dest = destType == PixelColorType.Indexed ? CreateImage("SNES 4bpp", 0, 2) : CreateDirectImage(2);
        var blank = blankSource ? source : dest;
        var arranger = blank is IndexedImage indexed ? indexed.Arranger : ((DirectImage)blank).Arranger;
        arranger.ResetElement(1, 0);

        var result = Copy(source, dest, new Point(4, 0), new Point(4, 0), 8, 8,
            PixelRemapOperation.RemapByExactIndex, PixelRemapOperation.RemapByExactPaletteColors);

        var expected = blankSource ? "Source image copy region contains blank elements" : "Destination image paste region contains blank elements";
        Assert.Equal(expected, result.AsError.Reason);
    }

    [Theory]
    [InlineData(PixelRemapOperation.RemapByExactIndex)]
    [InlineData(PixelRemapOperation.RemapByExactPaletteColors)]
    public void CopyPixels_DirectToIndexed_WritesExactPaletteIndex(PixelRemapOperation operation)
    {
        var source = CreateDirectImage();
        for (int i = 0; i < source.Image.Length; i++)
            source.Image[i] = _palette[i % 16];
        var dest = CreateImage("SNES 4bpp", 0, palette: _reversedPalette);

        var result = ImageCopier.CopyPixels(source, dest, Point.Empty, Point.Empty, 8, 8, operation);

        Assert.True(result.HasSucceeded);
        Assert.Equal(Enumerable.Range(0, 64).Select(i => (byte)(15 - i % 16)), dest.Image);
    }

    [Theory]
    [InlineData(PixelRemapOperation.RemapByExactIndex)]
    [InlineData(PixelRemapOperation.RemapByExactPaletteColors)]
    public void CopyPixels_DirectToIndexed_ColorMissingFromPalette_FailsWithoutChange(PixelRemapOperation operation)
    {
        var source = CreateDirectImage();
        Array.Fill(source.Image, _palette[2]);
        source.Image[10] = new ColorRgba32(1, 2, 3, 255);
        var dest = CreateImage("SNES 4bpp", 0);

        var result = ImageCopier.CopyPixels(source, dest, Point.Empty, Point.Empty, 8, 8, operation);

        Assert.Equal(NoSuitableMethod, result.AsError.Reason);
        Assert.All(dest.Image, x => Assert.Equal(0, x));
    }

    [Fact]
    public void CopyPixels_IndexedToDirect_WritesPaletteColors()
    {
        var source = CreateImage("SNES 4bpp", 0);
        for (int i = 0; i < source.Image.Length; i++)
            source.Image[i] = (byte)(i % 16);
        var dest = CreateDirectImage();

        var result = ImageCopier.CopyPixels(source, dest, Point.Empty, Point.Empty, 8, 8);

        Assert.True(result.HasSucceeded);
        Assert.Equal(source.Image.Select(x => _palette[x]), dest.Image);
    }

    [Fact]
    public void CopyPixels_DirectToDirect_CopiesColorsAtOffsets()
    {
        var source = CreateDirectImage();
        TestImageGenerator.Flatten(TestImageGenerator.RandomColors(8, 8, 41)).CopyTo(source.Image, 0);
        var dest = CreateDirectImage(2);

        var result = ImageCopier.CopyPixels(source, dest, new Point(2, 1), new Point(10, 2), 4, 5);

        Assert.True(result.HasSucceeded);
        for (int y = 0; y < dest.Height; y++)
        {
            for (int x = 0; x < dest.Width; x++)
            {
                var inPaste = x >= 10 && x < 14 && y >= 2 && y < 7;
                Assert.Equal(inPaste ? source.GetPixel(x - 8, y - 1) : default, dest.GetPixel(x, y));
            }
        }
    }
}
