using System;
using System.Threading.Tasks;
using ImageMagitek.UnitTests.TestFactories;
using TileShop.Shared.Interactions;
using TileShop.UI.ViewModels;
using Xunit;
using static ImageMagitek.UnitTests.TestFactories.GraphicsEditorTestFactory;

namespace ImageMagitek.UnitTests.Graphics;

public class GraphicsEditorModeTests
{
    private readonly ScatteredArranger _projectArranger = CreateArranger(3, 2);
    private readonly ScatteredArranger _pasted = CreateArranger(2, 2);
    private readonly ScriptedInteractionService _interactions = new();
    private readonly TestProjectService _projects = CreateProjectService();

    [Fact]
    public async Task ChangeEditMode_Unmodified_SwitchesWithoutPrompt()
    {
        var editor = CreateEditor(_projectArranger, _interactions, _projects);

        await editor.ChangeEditModeCommand.ExecuteAsync(GraphicsEditMode.Draw);

        Assert.Equal(GraphicsEditMode.Draw, editor.EditMode);
        Assert.Empty(_interactions.Prompts);
    }

    [Fact]
    public async Task ChangeEditMode_ModifiedYes_SavesThenSwitches()
    {
        var editor = CreateModifiedEditor();
        _interactions.Answers.Enqueue(PromptResult.Accept);

        await editor.ChangeEditModeCommand.ExecuteAsync(GraphicsEditMode.Draw);

        var prompt = Assert.Single(_interactions.Prompts);
        Assert.Equal(PromptChoices.YesNoCancel, prompt.Choices);
        Assert.Equal("Save Changes", prompt.Heading);
        Assert.Same(_pasted.GetElement(0, 0)?.Source, _projectArranger.GetElement(0, 0)?.Source);
        Assert.False(editor.IsModified);
        Assert.Equal(GraphicsEditMode.Draw, editor.EditMode);
    }

    [Fact]
    public async Task ChangeEditMode_ModifiedNo_DiscardsThenSwitches()
    {
        var original = _projectArranger.GetElement(0, 0)?.Source;
        var editor = CreateModifiedEditor();
        _interactions.Answers.Enqueue(PromptResult.Reject);

        await editor.ChangeEditModeCommand.ExecuteAsync(GraphicsEditMode.Draw);

        Assert.Single(_interactions.Prompts);
        Assert.Same(original, editor.WorkingArranger.GetElement(0, 0)?.Source);
        Assert.Same(original, _projectArranger.GetElement(0, 0)?.Source);
        Assert.False(editor.IsModified);
        Assert.Equal(GraphicsEditMode.Draw, editor.EditMode);
    }

    [Fact]
    public async Task ChangeEditMode_ModifiedCancel_KeepsModeAndChanges()
    {
        var editor = CreateModifiedEditor();
        _interactions.Answers.Enqueue(PromptResult.Cancel);

        await editor.ChangeEditModeCommand.ExecuteAsync(GraphicsEditMode.Draw);

        Assert.Single(_interactions.Prompts);
        Assert.Same(_pasted.GetElement(0, 0)?.Source, editor.WorkingArranger.GetElement(0, 0)?.Source);
        Assert.True(editor.IsModified);
        Assert.Single(editor.UndoHistory);
        Assert.Equal(GraphicsEditMode.Arrange, editor.EditMode);
    }

    [Fact]
    public async Task ChangeEditMode_YesButSaveFails_KeepsModeAndStaysModified()
    {
        var editor = CreateModifiedEditor();
        _interactions.Answers.Enqueue(PromptResult.Accept);
        _projects.FindProjectException = new InvalidOperationException("disk unavailable");

        await editor.ChangeEditModeCommand.ExecuteAsync(GraphicsEditMode.Draw);

        var alert = Assert.Single(_interactions.Alerts);
        Assert.Equal("Save Error", alert.Heading);
        Assert.Contains("disk unavailable", alert.Message);
        Assert.True(editor.IsModified);
        Assert.Equal(GraphicsEditMode.Arrange, editor.EditMode);
    }

    [Fact]
    public async Task ChangeEditMode_DrawWithSelection_ClipsUntilLeavingDraw()
    {
        var editor = CreateEditor(_projectArranger, _interactions, _projects);
        editor.SelectAll();

        await editor.ChangeEditModeCommand.ExecuteAsync(GraphicsEditMode.Draw);

        Assert.True(editor.IsDrawClipActive);
        Assert.Equal((0, 0, 24, 16), (editor.DrawClipRect!.SnappedLeft, editor.DrawClipRect.SnappedTop,
            editor.DrawClipRect.SnappedWidth, editor.DrawClipRect.SnappedHeight));
        Assert.False(editor.Selection.HasSelection);

        await editor.ChangeEditModeCommand.ExecuteAsync(GraphicsEditMode.Arrange);

        Assert.False(editor.IsDrawClipActive);
        Assert.Null(editor.DrawClipRect);

        await editor.ChangeEditModeCommand.ExecuteAsync(GraphicsEditMode.Draw);

        Assert.False(editor.IsDrawClipActive);
        Assert.Null(editor.DrawClipRect);
    }

    private GraphicsEditorViewModel CreateModifiedEditor()
    {
        var editor = CreateEditor(_projectArranger, _interactions, _projects);
        PasteElements(editor, _pasted);
        Assert.True(editor.IsModified);
        return editor;
    }
}
