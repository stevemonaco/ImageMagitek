# TileShop and ImageMagitek

### [**Download the latest release**](https://github.com/stevemonaco/ImageMagitek/releases) | [**CLI reference**](docs/cli.md) | [**Wiki**](https://github.com/stevemonaco/ImageMagitek/wiki)

[![TileShop showcase: opening a Final Fantasy II project, browsing its graphics and editing pixels](docs/media/tileshop-showcase.png)](docs/media/tileshop-showcase.mp4)

*Click the image to watch the showcase video.*

**TileShop** is a cross-platform editor for graphics embedded in retro game ROMs and other binaries. It is built for the tedious part of ROM hacking and translation: finding graphics that have no header or identifier, decoding them with the right codec and palette, arranging scattered tiles into readable images, and writing edits back into the file.

- Browse any file as graphics with codecs for the NES, SNES, GBA, Genesis, Game Gear, PSX, N64, Neo Geo Pocket Color, Virtual Boy and more, defined in XML and extensible with plugins.
- Arrange tiles from anywhere in a file into scattered arrangers, and save them in a project alongside palettes and data files.
- Draw and edit pixels in place with pencil, flood fill, color picker and color remapping, with undo and redo.
- Edit palettes stored in the ROM, in the project, or in JASC `.pal` and GIMP `.gpl` files.
- Export arrangers to PNG for editing in any image editor, and import them back with a preview of every changed pixel.

**TileShopCLI** exports and imports the arrangers of an existing TileShop project from the command line, for build toolchains and batch work. See the [CLI reference](docs/cli.md).

**ImageMagitek** is the .NET library behind both: codecs, palettes, arrangers, image import and export, and project serialization.

# Installation

Download the zip for your platform from the [releases page](https://github.com/stevemonaco/ImageMagitek/releases) and extract it anywhere. Releases are self-contained single-file builds: no .NET installation is needed.

| Platform | Status |
|---|---|
| Windows x64 | Supported |
| Linux x64 | Built, untested |
| macOS arm64 | Built, untested (unsigned) |

Keep the `_codecs`, `_palettes` and `_schemas` folders next to the executable. Plugin codecs go in `_plugins/<Name>/<Name>.dll`.

# Building from source

Requires the .NET 11 SDK.

```
dotnet build TileShop.UI/TileShop.UI.csproj -c Debug
dotnet test ImageMagitek.UnitTests
```

Release packages are built with `pwsh ./publish.ps1 -Rid win-x64` (also `linux-x64`, `osx-arm64`, `osx-x64`), which builds, runs the tests and writes zips to `publish/<rid>`.

The architecture, design decisions and feature specs live in [`docs/`](docs/ARCHITECTURE.md).

# Tech Stack

- C# / .NET 11
- [Avalonia](https://github.com/AvaloniaUI/Avalonia) for the cross-platform UI

# Major Third Party Dependencies

Big thanks to the authors of these open source libraries for making this project much higher quality than otherwise possible

- [Dock](https://github.com/wieslawsoltes/Dock) for the docking window layout
- [Semi.Avalonia](https://github.com/irihitech/Semi.Avalonia) for styling and theming
- [Xaml.Behaviors.Avalonia](https://github.com/wieslawsoltes/Xaml.Behaviors) for XAML behaviors
- [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) for the MVVM framework
- [Microsoft.Extensions.DependencyInjection](https://github.com/dotnet/runtime) for dependency injection
- [StbImageSharp](https://github.com/StbSharp/StbImageSharp) and [StbImageWriteSharp](https://github.com/StbSharp/StbImageWriteSharp) for loading and saving PNG images
- [ColorMinePortable](https://github.com/muak/ColorMinePortable) for perceptual color matching
- [OneOf](https://github.com/mcintyre321/OneOf) for result types from domain actions
- [McMaster.NETCore.Plugins](https://github.com/natemcmaster/DotNetCorePlugins) for plugin loading
- [Serilog](https://github.com/serilog/serilog) for logging
- [System.CommandLine](https://github.com/dotnet/command-line-api) for the CLI's command parsing
- [Monaco.PathTree](https://github.com/stevemonaco/Monaco.PathTree) for the project tree
- [PanAndZoom](https://github.com/wieslawsoltes/PanAndZoom), whose ideas shaped the infinite canvas control
- [Lucide](https://lucide.dev) for the toolbar icons (ISC License)

The TileShop.WPF client's source is preserved on the `wpf` branch.

# External Contributors

Thanks to these people for helping push TileShop along

FCandChill - Testing/bug reports

Kajitani-Eizan - Testing/bug reports, 8bpp GBA codec
