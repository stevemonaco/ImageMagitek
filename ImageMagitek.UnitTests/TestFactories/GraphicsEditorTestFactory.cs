using System;
using ImageMagitek.Codec;
using ImageMagitek.Colors;
using ImageMagitek.PluginSamples;
using ImageMagitek.Project;
using ImageMagitek.Project.Serialization;
using ImageMagitek.Services;
using ImageMagitek.Services.Stores;
using ImageMagitek.UnitTests.Fixtures;
using Microsoft.Extensions.Logging.Abstractions;
using TileShop.Shared.Interactions;
using TileShop.Shared.Models;
using TileShop.Shared.Services;
using TileShop.UI.Models;
using TileShop.UI.ViewModels;

namespace ImageMagitek.UnitTests.TestFactories;

/// <summary>
/// Builds a real <see cref="GraphicsEditorViewModel"/> over in-memory arrangers, with a scripted interaction service and a stub project service.
/// </summary>
public static class GraphicsEditorTestFactory
{
    public static readonly Palette Palette = TestImageGenerator.CreateDistinctPalette(4);

    public static ScatteredArranger CreateArranger(int elemsX, int elemsY, DataSource? source = null) =>
        ArrangerTestFactory.CreateArranger(PixelColorType.Indexed, elemsX, elemsY,
            (_, _) => new IndexedCodecPluginAdapter(new Psx4BppCodec(), Palette, 8, 8), source);

    public static TestProjectService CreateProjectService() => new(ProjectFixtures.CreateSerializerFactory(new ColorFactory()));

    public static GraphicsEditorViewModel CreateEditor(Arranger arranger, IInteractionService? interactions = null,
        TestProjectService? projectService = null, IProjectResource? originatingResource = null)
    {
        var preferences = new UserPreferencesStore(TestPaths.CreateTempPath(".json"), NullLogger<UserPreferencesStore>.Instance);

        return new GraphicsEditorViewModel(arranger, interactions ?? new ScriptedInteractionService(), CodecFixture.Shared.CodecService,
            new ColorFactory(), new PaletteStore(Palette, [Palette]), new ElementStore(), projectService ?? CreateProjectService(),
            preferences, NullLogger<GraphicsEditorViewModel>.Instance)
        {
            OriginatingProjectResource = originatingResource ?? arranger
        };
    }

    public static void PasteElements(GraphicsEditorViewModel editor, ScatteredArranger from, int x = 0, int y = 0)
    {
        var paste = new ArrangerPaste(from.CopyElements(), SnapMode.Element);
        paste.Rect.MoveTo(x, y);
        editor.ApplyPaste(paste);
    }

    public static void DeleteAllElements(GraphicsEditorViewModel editor)
    {
        editor.SelectAll();
        editor.DeleteElementSelection();
    }
}

/// <summary>
/// A <see cref="ProjectService"/> whose same-project check returns <see cref="SameProject"/> and whose project lookup can be made to throw.
/// </summary>
public sealed class TestProjectService(IProjectSerializerFactory serializerFactory) : ProjectService(serializerFactory)
{
    public bool SameProject { get; set; } = true;
    public Exception? FindProjectException { get; set; }

    public override bool AreResourcesInSameProject(IProjectResource a, IProjectResource b) => SameProject;

    public override ProjectTree? FindContainingProject(IProjectResource resource) =>
        FindProjectException is { } ex ? throw ex : base.FindContainingProject(resource);
}
