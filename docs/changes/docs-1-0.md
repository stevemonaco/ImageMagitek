# User documentation for 1.0

## Why

- README (done): said .NET 6, listed Autofac and Jot, showed the old app, and did not document the CLI. Toolchain users find the CLI from the repository page.
- Release notes: the codec behavior changes recorded in LIB-CODECS ("Codec rework behavior changes"), the project format 1.0 changes ([LIB-PROJECT-FORMAT](../specs/lib/project-format.md)) and the CLI rework reach users nowhere. The release workflow ([CLI-PUBLISH](../specs/cli/publish.md)) needs `docs/release-notes/<Version>.md` as the release body.

## What

- **README** is current (done): what TileShop is, a showcase video of the app on the FF2 test project (`docs/media/tileshop-showcase.mp4`, with a still as its poster), .NET 11, the dependency list, build and test commands, the supported and untested platforms, and a short CLI paragraph linking to `docs/cli.md`.
- **`docs/cli.md`** (done) is the CLI reference for users: each verb with its options, the exit-code table, the export folder layout (mirrors the project paths), plugins and `--log`.
- **`docs/release-notes/1.0.md`** is the 1.0 release body.

## Decisions

- **The CLI reference lives in `docs/cli.md`, linked from the README.** It is versioned with the code and keeps the README short. It is written from [CLI-COMMANDS](../specs/cli/cli.md) and checked against `TileShopCLI --help` from the published build. To keep it from drifting, CLI-COMMANDS names it as the user documentation a CLI change must update. Rejected: the full reference in the README (crowds the page), a lean README section deferring options to `--help` (no browsable reference), and wiki only (not versioned with the code).
- **Release notes as one file per version** (`docs/release-notes/<version>.md`), used verbatim as the GitHub release body. Rejected: a growing `CHANGELOG.md` and notes written only on GitHub (see [CLI-PUBLISH](../specs/cli/publish.md) Decisions).
- **No authoring guides at 1.0.** The codec XML and plugin authoring guides stay in the backlog. Rejected for now: a codec XML guide alone for 1.0.

## Spec changes

- **CLI-COMMANDS** (done): `sources` adds `docs/cli.md`; Decisions names it as the user-facing reference a CLI change must update.

## Tasks

1. ~~**`docs/cli.md`**~~ Done; verbs and options checked against the Debug build's `--help`. Recheck against the published build during the release QA pass.
2. ~~**README**~~ Done, with the showcase video and a .NET 11 stack. Before release, upload the mp4 through GitHub's web editor if it should play inline (a repository-relative video only links).
3. **Release notes** `docs/release-notes/1.0.md`, written last, after the other 1.0 proposals land:
   - Requirements: self-contained ReadyToRun builds, no .NET install. Platforms: win-x64 supported; linux-x64 and osx-arm64 untested.
   - Codec behavior changes from LIB-CODECS "Codec rework behavior changes": Genesis 4bpp, SNES Mode 7, Virtual Boy 2bpp and NGPC 2bpp now show correct colors that differ from earlier versions; N64 RGBA32 reads `.z64` order; N64 RGBA16 reports 16 bpp; PSX 16bpp keeps STP; all codec XMLs now ship.
   - Project format 1.0 changes from [LIB-PROJECT-FORMAT](../specs/lib/project-format.md) (format 1.0; 0.9 projects open as 1.0; newer formats are refused) and scattered color sources (LIB-PALETTES, LIB-PROJECT-FORMAT: the `scatteredcolor` element, and `filesource` no longer accepting `bitoffset`).
   - The new default palette `Vivid` and its alternates (LIB-PALETTES-038): elements on the global default palette look different. `DefaultRgba32` is renamed `Classic`; projects naming it still load (LIB-PROJECT-FORMAT-059). The default palette is chosen in Preferences (UI-SHELL-120).
   - The welcome screen ([UI-WELCOME](../specs/ui/welcome.md)).
   - CLI changes from CLI-COMMANDS (System.CommandLine, awaited exit codes, `--log`, import options, plugins, read-only skip), linking `docs/cli.md`.
   - Read-only data files now open read-only (LIB-DATASOURCE-021).
   - Plugin codecs may fix one dimension by declaring a 0 resize increment for it; TileShop disables that size box (LIB-PLUGINS-009, UI-GRAPHICS-EDITOR-024).
   - Plugins built for earlier versions must be rebuilt against `ImageMagitek.Plugins.Contracts` (LIB-PLUGINS); TileShop reports them at startup.
4. **Close.** Delete the backlog's release-notes line under "Release engineering and documentation". Delete this proposal.

## Open questions

None.
