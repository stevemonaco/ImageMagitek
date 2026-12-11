using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.Messaging;
using ImageMagitek.UnitTests.TestFactories;
using TileShop.Shared.Messages;
using TileShop.Shared.Models;
using TileShop.UI.Models;
using TileShop.UI.ViewModels;
using Xunit;
using static ImageMagitek.UnitTests.TestFactories.GraphicsEditorTestFactory;

namespace ImageMagitek.UnitTests.Graphics;

public class GraphicsEditorElementPasteTests
{
    [Fact]
    public void ApplyPaste_AboveAndLeftOfArranger_CropsCopy()
    {
        var editor = CreateEditor(sameProject: true);
        var copy = CreateArranger(2, 2).CopyElements();
        var before = editor.WorkingArranger.EnumerateElements().ToArray();

        editor.ApplyPaste(CreatePaste(copy, -8, -8));

        AssertCells(editor.WorkingArranger, before, (0, 0, copy.Elements[1, 1]));
        Assert.True(editor.IsModified);
    }

    [Fact]
    public void ApplyPaste_PastRightAndBottomOfArranger_CropsCopy()
    {
        var editor = CreateEditor(sameProject: true);
        var copy = CreateArranger(2, 2).CopyElements();
        var before = editor.WorkingArranger.EnumerateElements().ToArray();

        editor.ApplyPaste(CreatePaste(copy, 16, 8));

        AssertCells(editor.WorkingArranger, before, (2, 1, copy.Elements[0, 0]));
        Assert.True(editor.IsModified);
    }

    [Fact]
    public void ApplyPaste_FromAnotherProject_IsRefused()
    {
        var editor = CreateEditor(sameProject: false);
        var copy = CreateArranger(2, 2).CopyElements();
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

    private static GraphicsEditorViewModel CreateEditor(bool sameProject)
    {
        var projects = CreateProjectService();
        projects.SameProject = sameProject;
        return GraphicsEditorTestFactory.CreateEditor(CreateArranger(3, 2), projectService: projects);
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
}
