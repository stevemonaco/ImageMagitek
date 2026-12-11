using System.Drawing;
using System.Linq;
using ImageMagitek.Codec;
using ImageMagitek.Colors;
using ImageMagitek.PluginSamples;
using ImageMagitek.UnitTests.TestFactories;
using Xunit;

namespace ImageMagitek.UnitTests.ArrangerTests;

public class ElementCopierTests
{
    private static readonly Palette _palette = TestImageGenerator.CreateDistinctPalette(4);

    private static ScatteredArranger Create(int elemsX, int elemsY, int elementWidth = 8, int elementHeight = 8)
    {
        var arranger = ArrangerTestFactory.CreateArranger(PixelColorType.Indexed, elemsX, elemsY,
            (_, _) => new IndexedCodecPluginAdapter(new Psx4BppCodec(), _palette, elementWidth, elementHeight));
        var source = arranger.GetElement(0, 0)!.Value.Source;
        source.Write(BitAddress.Zero, TestImageGenerator.RandomBytes((int)source.Length, 17));
        return arranger;
    }

    [Fact]
    public void CopyElements_SourceAndDestOffsets_PlacesEachElementAtItsOffset()
    {
        var source = Create(4, 3);
        var dest = new ScatteredArranger("dest", PixelColorType.Indexed, ElementLayout.Tiled, 3, 2, 8, 8);

        var result = ElementCopier.CopyElements(source.CopyElements(), dest, new Point(2, 1), new Point(1, 0), 2, 2);

        Assert.True(result.HasSucceeded);
        Assert.Null(dest.GetElement(0, 0));
        Assert.Null(dest.GetElement(0, 1));
        for (int y = 0; y < 2; y++)
        {
            for (int x = 0; x < 2; x++)
            {
                var expected = source.GetElement(x + 2, y + 1)!.Value;
                var actual = dest.GetElement(x + 1, y)!.Value;
                Assert.Same(expected.Source, actual.Source);
                Assert.Equal(expected.SourceAddress, actual.SourceAddress);
                Assert.Equal(((x + 1) * 8, y * 8), (actual.X1, actual.Y1));
            }
        }
    }

    [Fact]
    public void CopyElements_EmptyCopiedCell_LeavesDestCellUnchanged()
    {
        var source = Create(2, 1);
        source.ResetElement(1, 0);
        var dest = Create(2, 1);
        var kept = dest.GetElement(1, 0);

        var result = ElementCopier.CopyElements(source.CopyElements(), dest, Point.Empty, Point.Empty, 2, 1);

        Assert.True(result.HasSucceeded);
        Assert.Equal(source.GetElement(0, 0)!.Value.SourceAddress, dest.GetElement(0, 0)!.Value.SourceAddress);
        Assert.Same(source.GetElement(0, 0)!.Value.Source, dest.GetElement(0, 0)!.Value.Source);
        Assert.Equal(kept, dest.GetElement(1, 0));
    }

    [Theory]
    [InlineData(0, 0, 2, 0, 2, 1)]
    [InlineData(0, 0, 0, 1, 1, 2)]
    [InlineData(3, 0, 0, 0, 2, 1)]
    [InlineData(0, 2, 0, 0, 1, 2)]
    public void CopyElements_Overrun_FailsWithoutChange(int sourceX, int sourceY, int destX, int destY, int width, int height)
    {
        var copy = Create(4, 3).CopyElements();
        var dest = Create(3, 2);
        var before = dest.EnumerateElements().ToArray();

        var result = ElementCopier.CopyElements(copy, dest, new Point(sourceX, sourceY), new Point(destX, destY), width, height);

        Assert.True(result.HasFailed);
        Assert.Equal(before, dest.EnumerateElements().ToArray());
    }

    [Fact]
    public void CopyElements_ElementPixelSizeMismatch_FailsWithoutChange()
    {
        var copy = Create(1, 1).CopyElements();
        var dest = Create(2, 2, 16, 16);
        var before = dest.EnumerateElements().ToArray();

        var result = ElementCopier.CopyElements(copy, dest, Point.Empty, Point.Empty, 1, 1);

        Assert.True(result.HasFailed);
        Assert.Equal(before, dest.EnumerateElements().ToArray());
    }

    [Fact]
    public void CopyElements_ColorTypeMismatch_FailsWithoutChange()
    {
        var copy = Create(1, 1).CopyElements();
        var dest = new ScatteredArranger("dest", PixelColorType.Direct, ElementLayout.Tiled, 2, 2, 8, 8);

        var result = ElementCopier.CopyElements(copy, dest, Point.Empty, Point.Empty, 1, 1);

        Assert.True(result.HasFailed);
        Assert.All(dest.EnumerateElements(), x => Assert.Null(x));
    }

    [Fact]
    public void CopyElements_SingleLayoutDest_TakesOnlyOneElement()
    {
        var copy = Create(2, 1, 16, 16).CopyElements();
        var dest = new ScatteredArranger("dest", PixelColorType.Indexed, ElementLayout.Single, 1, 1, 16, 16);

        Assert.True(ElementCopier.CopyElements(copy, dest, Point.Empty, Point.Empty, 2, 1).HasFailed);
        Assert.Null(dest.GetElement(0, 0));

        Assert.True(ElementCopier.CopyElements(copy, dest, new Point(1, 0), Point.Empty, 1, 1).HasSucceeded);
        Assert.Equal(copy.Elements[1, 0]!.Value.SourceAddress, dest.GetElement(0, 0)!.Value.SourceAddress);
    }

    [Fact]
    public void ToPixelCopy_RendersSamePixels()
    {
        var source = Create(3, 2);
        var copy = source.CopyElements(1, 0, 2, 2);

        var pixels = Assert.IsType<IndexedPixelCopy>(copy.ToPixelCopy());

        Assert.Equal(new IndexedImage(source, 8, 0, 16, 16).Image, pixels.Image.Image);
    }
}
