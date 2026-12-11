using ImageMagitek;
using ImageMagitek.Colors;
using ImageMagitek.Project;

namespace TileShop.Shared.Messages;

public record AddScatteredArrangerFromCopyMessage(ElementCopy Copy, IProjectResource ProjectResource);
public record NotifyStatusMessage(string NotifyMessage);
public record PaletteColorAssignedMessage(Palette Palette, int Index, IColor Color);
public record ImportImageIntoArrangerMessage(ScatteredArranger Arranger, System.Drawing.Rectangle Bounds);
