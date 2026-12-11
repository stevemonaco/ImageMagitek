using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Messaging;
using ImageMagitek.Codec;
using ImageMagitek.Colors;
using ImageMagitek.PluginSamples;
using ImageMagitek.Project;
using ImageMagitek.Project.Serialization;
using ImageMagitek.Services;
using ImageMagitek.Services.Stores;
using ImageMagitek.UnitTests.Fixtures;
using ImageMagitek.UnitTests.TestFactories;
using Microsoft.Extensions.Logging.Abstractions;
using TileShop.Shared.Interactions;
using TileShop.Shared.Messages;
using TileShop.Shared.Models;
using TileShop.Shared.Services;
using TileShop.UI.Models;
using TileShop.UI.ViewModels;
using Xunit;

namespace ImageMagitek.UnitTests.Graphics;

public class GraphicsEditorElementPasteTests
{
    private static readonly Palette _palette = TestImageGenerator.CreateDistinctPalette(4);

    private static ScatteredArranger Create(int elemsX, int elemsY) =>
        ArrangerTestFactory.CreateArranger(PixelColorType.Indexed, elemsX, elemsY,
            (_, _) => new IndexedCodecPluginAdapter(new Psx4BppCodec(), _palette, 8, 8));

    [Fact]
    public void ApplyPaste_AboveAndLeftOfArranger_CropsCopy()
    {
        var editor = CreateEditor(Create(3, 2), sameProject: true);
        var copy = Create(2, 2).CopyElements();
        var before = editor.WorkingArranger.EnumerateElements().ToArray();

        editor.ApplyPaste(CreatePaste(copy, -8, -8));

        AssertCells(editor.WorkingArranger, before, (0, 0, copy.Elements[1, 1]));
        Assert.True(editor.IsModified);
    }

    [Fact]
    public void ApplyPaste_PastRightAndBottomOfArranger_CropsCopy()
    {
        var editor = CreateEditor(Create(3, 2), sameProject: true);
        var copy = Create(2, 2).CopyElements();
        var before = editor.WorkingArranger.EnumerateElements().ToArray();

        editor.ApplyPaste(CreatePaste(copy, 16, 8));

        AssertCells(editor.WorkingArranger, before, (2, 1, copy.Elements[0, 0]));
        Assert.True(editor.IsModified);
    }

    [Fact]
    public void ApplyPaste_FromAnotherProject_IsRefused()
    {
        var editor = CreateEditor(Create(3, 2), sameProject: false);
        var copy = Create(2, 2).CopyElements();
        var before = editor.WorkingArranger.EnumerateElements().ToArray();
        var statuses = new List<string>();
        var recipient = new object();
        WeakReferenceMessenger.Default.Register<NotifyStatusMessage>(recipient, (_, m) => { lock (statuses) statuses.Add(m.NotifyMessage); });

        try
        {
            editor.ApplyPaste(CreatePaste(copy, 0, 0));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(recipient);
        }

        Assert.Equal(before, editor.WorkingArranger.EnumerateElements().ToArray());
        Assert.False(editor.IsModified);
        Assert.Empty(editor.UndoHistory);
        Assert.Contains("Copying arranger elements across projects is not permitted", statuses);
    }

    private static ArrangerPaste CreatePaste(ElementCopy copy, int x, int y)
    {
        var paste = new ArrangerPaste(copy, SnapMode.Element);
        paste.Rect.MoveTo(x, y);
        return paste;
    }

    private static void AssertCells(Arranger arranger, ArrangerElement?[] before, params (int X, int Y, ArrangerElement? Pasted)[] pasted)
    {
        var width = arranger.ArrangerElementSize.Width;
        for (int y = 0; y < arranger.ArrangerElementSize.Height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var actual = arranger.GetElement(x, y);
                var expected = pasted.FirstOrDefault(p => p.X == x && p.Y == y) is { Pasted: { } el } ? el : before[y * width + x];
                Assert.Same(expected?.Source, actual?.Source);
                Assert.Equal(expected?.SourceAddress, actual?.SourceAddress);
            }
        }
    }

    private static GraphicsEditorViewModel CreateEditor(ScatteredArranger arranger, bool sameProject)
    {
        var colorFactory = new ColorFactory();
        var preferences = new UserPreferencesStore(TestPaths.CreateTempPath(".json"), NullLogger<UserPreferencesStore>.Instance);

        return new GraphicsEditorViewModel(arranger, new SilentInteractionService(), CodecFixture.Shared.CodecService, colorFactory,
            new PaletteStore(_palette, [_palette]), new ElementStore(),
            new FixedProjectService(ProjectFixtures.CreateSerializerFactory(colorFactory), sameProject), preferences,
            NullLogger<GraphicsEditorViewModel>.Instance);
    }

    private sealed class FixedProjectService(IProjectSerializerFactory serializerFactory, bool sameProject) : ProjectService(serializerFactory)
    {
        public override bool AreResourcesInSameProject(IProjectResource a, IProjectResource b) => sameProject;
    }

    private sealed class SilentInteractionService : IInteractionService
    {
        public Task AlertAsync(string heading, string message) => Task.CompletedTask;
        public Task<PromptResult> PromptAsync(PromptChoice choices, string heading, string message) => throw new NotSupportedException();
        public Task<TResult?> RequestAsync<TResult>(IRequestMediator<TResult> mediator) => throw new NotSupportedException();
    }
}
