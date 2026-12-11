# Release checklist

Run on every release's draft before publishing it. Use the draft's `TileShop-win-x64` and `TileShopCLI-win-x64` zips, extracted to a fresh folder on a machine or VM without the .NET SDK. A failing check becomes a bug line in [BACKLOG.md](BACKLOG.md); one that meets the ARCHITECTURE §1 bar blocks publishing until it is fixed and rechecked.

## Draft

- [ ] The draft is named `v<Version>`, targets the release commit, and its body is `docs/release-notes/<Version>.md`.
- [ ] Six zips are attached, each named for the version: TileShop and TileShopCLI for win-x64, linux-x64 and osx-arm64.

## TileShop

- [ ] `TileShop.UI.exe` starts with no .NET installed.
- [ ] The welcome screen shows a demo banner, and `_demo` holds all seven `*.bin` files (UI-WELCOME, CLI-PUBLISH-017).
- [ ] Help → About shows `<Version>+<7-char hash>` matching the draft's commit, and "No plugin codecs loaded" (UI-SHELL-043).
- [ ] With the sample plugin in `_plugins/ImageMagitek.PluginSamples/`, About lists its codecs.
- [ ] Extract the repo's `ImageMagitek/_xmlprojectsamples/FF2.zip`, put its ROM beside it, and open the project: arrangers render, a pixel edit saves, and the project reopens with the edit.

## TileShopCLI

- [ ] `TileShopCLI.exe` starts with no .NET installed.
- [ ] `--version` prints the same version as About; `--help`, `export --help` and `--version` exit 0.
- [ ] `print`, `export`, `exportall`, `import` and `importall` run against that FF2 project and return the exit codes in [cli.md](cli.md) (the CLI is trimmed only in this build).
- [ ] With the sample plugin under `_plugins`, an arranger using "Last Armageddon Font" exports, and `importall` skips it as read-only.
