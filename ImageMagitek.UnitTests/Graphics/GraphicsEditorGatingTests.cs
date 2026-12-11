using System;
using System.IO;
using System.Threading.Tasks;
using ImageMagitek.UnitTests.Fixtures;
using ImageMagitek.UnitTests.TestFactories;
using TileShop.UI.ViewModels;
using Xunit;
using static ImageMagitek.UnitTests.TestFactories.GraphicsEditorTestFactory;

namespace ImageMagitek.UnitTests.Graphics;

public sealed class GraphicsEditorGatingTests : IDisposable
{
    private readonly TempDataFiles _files = new();
    private readonly TestProjectService _projects = CreateProjectService();
    private readonly ScriptedInteractionService _interactions = new();

    [Fact]
    public async Task ReadOnlyArranger_CannotDrawAndRefusesDrawMode()
    {
        var editor = CreateEditor(CreateReadOnlyArranger(), _interactions, _projects);

        await editor.ChangeEditModeCommand.ExecuteAsync(GraphicsEditMode.Draw);

        Assert.False(editor.CanDraw);
        Assert.Equal("reads data file 'readonly.bin', which is read-only", editor.ReadOnlyReason);
        Assert.Equal(GraphicsEditMode.Arrange, editor.EditMode);
        Assert.Empty(_interactions.Prompts);
    }

    [Fact]
    public async Task SaveChanges_ReadOnly_SkipsPixelWriteAndSavesArrangement()
    {
        var projectArranger = CreateReadOnlyArranger();
        var path = ((FileDataSource)projectArranger.GetElement(0, 0)!.Value.Source).FileLocation;
        var bytesBefore = File.ReadAllBytes(path);
        var pasted = CreateArranger(2, 2);
        var editor = CreateEditor(projectArranger, _interactions, _projects);
        PasteElements(editor, pasted);

        await editor.SaveChangesAsync();

        Assert.Empty(_interactions.Alerts);
        Assert.False(editor.IsModified);
        Assert.Same(pasted.GetElement(0, 0)?.Source, projectArranger.GetElement(0, 0)?.Source);
        Assert.Equal(bytesBefore, File.ReadAllBytes(path));
    }

    [Fact]
    public void StandaloneFile_DisablesAddAsScatteredArrangerWithHint()
    {
        var tree = _projects.OpenDataFile(_files.Create(new byte[2048], isReadOnly: false)).AsSuccess.Result;
        var source = (FileDataSource)tree.Root.Item;
        var codecFactory = CodecFixture.Shared.CodecFactory;
        var arranger = new SequentialArranger(8, 16, source, Palette, codecFactory, codecFactory.CreateCodec("SNES 2bpp")!);
        var editor = CreateEditor(arranger, _interactions, _projects, originatingResource: source);

        editor.SelectAll();

        Assert.True(editor.IsStandaloneFile);
        Assert.False(editor.CanAddSelectionAsScatteredArranger);
        Assert.Equal("Requires a project. Right-click the file in the project tree and choose Create Project from File...",
            editor.AddSelectionAsScatteredArrangerHint);
    }

    [Fact]
    public void NotStandaloneFile_AllowsAddAsScatteredArrangerWithoutHint()
    {
        var editor = CreateEditor(CreateArranger(3, 2), _interactions, _projects);

        editor.SelectAll();

        Assert.False(editor.IsStandaloneFile);
        Assert.True(editor.CanAddSelectionAsScatteredArranger);
        Assert.Null(editor.AddSelectionAsScatteredArrangerHint);
    }

    private ScatteredArranger CreateReadOnlyArranger() =>
        CreateArranger(3, 2, _files.Open("readonly.bin", TestImageGenerator.RandomBytes(3 * 2 * 32, 7)));

    public void Dispose()
    {
        _projects.CloseProjects();
        _files.Dispose();
    }
}
