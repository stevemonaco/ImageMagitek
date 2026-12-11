using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TileShop.Shared.Models;
using TileShop.UI.Models;
using TileShop.UI.ViewModels;
using Xunit;
using static ImageMagitek.UnitTests.TestFactories.GraphicsEditorTestFactory;

namespace ImageMagitek.UnitTests.HistoryTests;

public class GraphicsEditorHistoryWiringTests
{
    private readonly ScatteredArranger _projectArranger = CreateArranger(3, 2);
    private readonly ScatteredArranger _pasted = CreateArranger(2, 2);
    private readonly GraphicsEditorViewModel _editor;

    public GraphicsEditorHistoryWiringTests()
    {
        _editor = CreateEditor(_projectArranger);
    }

    private DataSource? OriginalSource => _projectArranger.GetElement(0, 0)?.Source;
    private DataSource? PastedSource => _pasted.GetElement(0, 0)?.Source;
    private DataSource? WorkingSource => _editor.WorkingArranger.GetElement(0, 0)?.Source;

    [Fact]
    public void UndoRedo_ModifiedExactlyWhileUndoListNonEmpty()
    {
        PasteElements(_editor, _pasted);
        DeleteAllElements(_editor);

        _editor.Undo();
        Assert.True(_editor.IsModified);

        _editor.Undo();
        Assert.False(_editor.IsModified);

        _editor.Redo();
        Assert.True(_editor.IsModified);
    }

    [Fact]
    public async Task HistoryChanges_NotifyCanUndoCanRedoAndCommands()
    {
        Assert.False(_editor.UndoCommand.CanExecute(null));
        Assert.False(_editor.RedoCommand.CanExecute(null));

        await AssertNotifiesAsync(() => PasteElements(_editor, _pasted), canUndo: true, canRedo: false);
        await AssertNotifiesAsync(_editor.Undo, canUndo: false, canRedo: true);
        await AssertNotifiesAsync(_editor.Redo, canUndo: true, canRedo: false);
        await AssertNotifiesAsync(_editor.SaveChangesAsync, canUndo: false, canRedo: false);
    }

    [Fact]
    public async Task SaveChanges_ClearsHistoryAndUndoReturnsToSavedState()
    {
        PasteElements(_editor, _pasted);
        DeleteAllElements(_editor);
        _editor.Undo();

        await _editor.SaveChangesAsync();

        AssertHistoryCleared();
        Assert.False(_editor.IsModified);
        AssertUndoReturnsTo(PastedSource);
    }

    [Fact]
    public void DiscardChanges_ClearsHistoryAndRestoresSavedArranger()
    {
        PasteElements(_editor, _pasted);
        DeleteAllElements(_editor);
        _editor.Undo();

        _editor.DiscardChanges();

        AssertHistoryCleared();
        Assert.False(_editor.IsModified);
        Assert.Same(OriginalSource, WorkingSource);
        AssertUndoReturnsTo(OriginalSource);
    }

    [Fact]
    public void ReloadFromSource_ClearsHistoryAndUndoReturnsToReloadedState()
    {
        PasteElements(_editor, _pasted);
        DeleteAllElements(_editor);
        _editor.Undo();

        _editor.ReloadFromSource();

        AssertHistoryCleared();
        AssertUndoReturnsTo(PastedSource);
    }

    [Fact]
    public void Undo_ArrangerAction_RebuildsImageAndGridlinesAndClearsOverlay()
    {
        PasteElements(_editor, _pasted);
        var bitmap = _editor.EditorBitmap;
        var gridlines = _editor.GridSettings.Gridlines;
        _editor.SelectAll();
        _editor.Paste = new ArrangerPaste(_pasted.CopyElements(), SnapMode.Element);

        _editor.Undo();

        Assert.Same(OriginalSource, WorkingSource);
        Assert.NotSame(bitmap, _editor.EditorBitmap);
        Assert.NotSame(gridlines, _editor.GridSettings.Gridlines);
        Assert.False(_editor.Selection.HasSelection);
        Assert.Null(_editor.Paste);
    }

    private void AssertHistoryCleared()
    {
        Assert.Empty(_editor.UndoHistory);
        Assert.Empty(_editor.RedoHistory);
        Assert.False(_editor.CanUndo);
        Assert.False(_editor.CanRedo);
    }

    private void AssertUndoReturnsTo(DataSource? expected)
    {
        DeleteAllElements(_editor);
        Assert.Null(_editor.WorkingArranger.GetElement(0, 0)?.Source);

        _editor.Undo();

        Assert.Same(expected, WorkingSource);
        Assert.False(_editor.CanUndo);
    }

    private Task AssertNotifiesAsync(Action act, bool canUndo, bool canRedo) =>
        AssertNotifiesAsync(() =>
        {
            act();
            return Task.CompletedTask;
        }, canUndo, canRedo);

    private async Task AssertNotifiesAsync(Func<Task> act, bool canUndo, bool canRedo)
    {
        var properties = new List<string?>();
        int undoNotified = 0, redoNotified = 0;
        void OnPropertyChanged(object? s, System.ComponentModel.PropertyChangedEventArgs e) => properties.Add(e.PropertyName);
        void OnUndoChanged(object? s, EventArgs e) => undoNotified++;
        void OnRedoChanged(object? s, EventArgs e) => redoNotified++;

        _editor.PropertyChanged += OnPropertyChanged;
        _editor.UndoCommand.CanExecuteChanged += OnUndoChanged;
        _editor.RedoCommand.CanExecuteChanged += OnRedoChanged;
        try
        {
            await act();
        }
        finally
        {
            _editor.PropertyChanged -= OnPropertyChanged;
            _editor.UndoCommand.CanExecuteChanged -= OnUndoChanged;
            _editor.RedoCommand.CanExecuteChanged -= OnRedoChanged;
        }

        Assert.Contains(nameof(GraphicsEditorViewModel.CanUndo), properties);
        Assert.Contains(nameof(GraphicsEditorViewModel.CanRedo), properties);
        Assert.True(undoNotified > 0);
        Assert.True(redoNotified > 0);
        Assert.Equal((canUndo, canRedo), (_editor.CanUndo, _editor.CanRedo));
        Assert.Equal((canUndo, canRedo), (_editor.UndoCommand.CanExecute(null), _editor.RedoCommand.CanExecute(null)));
    }
}
