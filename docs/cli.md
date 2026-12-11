# TileShop CLI

`TileShopCLI` exports the scattered arrangers of a TileShop project to PNG and imports edited PNGs back into the project's data files. It is meant for build toolchains: a ROM hack's build can export graphics for artists, then import their edits on every build, and branch on the exit code.

The CLI works on existing projects only. Create and edit projects, arrangers and palettes in TileShop, then point the CLI at the saved project file.

## Getting the CLI

Download `TileShopCLI-<platform>-v<version>.zip` from the GitHub releases page and unzip it anywhere. The build is self-contained, so no .NET install is needed. win-x64 is the supported platform; linux-x64 and osx-arm64 builds are provided but untested.

Keep the folders next to the executable (`_codecs`, `_palettes`, `_schemas` and the others). The CLI loads its codecs and palettes from its own folder, never from the current directory.

## Usage

```
TileShopCLI <verb> <arguments> [options]
```

| Verb | Arguments | Does |
|---|---|---|
| `print` | `<project>` | Lists every resource in the project with its type and resource key |
| `export` | `<project> <directory> <keys>...` | Exports the named scattered arrangers to PNG |
| `exportall` | `<project> <directory>` | Exports every scattered arranger to PNG |
| `import` | `<project> <directory> <keys>...` | Imports PNGs into the named scattered arrangers |
| `importall` | `<project> <directory>` | Imports a PNG into every scattered arranger |

- Verbs are lowercase. The PascalCase spellings `Print`, `Export`, `ExportAll`, `Import` and `ImportAll` also work; other casings do not. Options are lowercase only.
- Options go after the verb (`TileShopCLI print game.xml --log build.log`). An option placed before the verb is an argument error.
- `<project>` is the project file (`.xml`). `<directory>` is the folder the PNGs are written to or read from.
- Resource keys are the paths `print` shows, such as `/Monsters/D1 Raven`. The leading `/` is optional and `\` works as a separator. Quote keys that contain spaces.
- Only scattered arrangers can be exported or imported. Sequential arrangers, palettes and raw data files cannot.
- A path starting with `@` is taken literally; response files are not supported.

Every run first prints a banner, `TileShopCLI v<version> by Klarth`, and after running a verb or rejecting the arguments, one line describing the exit code, such as `Operation completed successfully`.

### Help and version

```
TileShopCLI --help
TileShopCLI <verb> --help
TileShopCLI --version
```

`-h` and `-?` are aliases of `--help`. `help <verb>` is not a command. Help and version exit with 0. The version has the form `1.0.0+abc1234`, where the suffix is the commit the build came from; include it in bug reports.

## Export folder layout

Exported files mirror the project tree: an arranger at `/Sprites/Hero` exports to `<directory>/Sprites/Hero.png`. Missing folders are created. `import` and `importall` read from the same layout, so a folder written by `exportall` can be edited in place and imported back without a manifest.

A PNG is paletted when the arranger's colors fit one PNG palette, and RGBA otherwise. Importing a paletted PNG whose palette still matches the arranger uses its pixel indices directly, so duplicate colors in a palette round-trip correctly.

## Verbs

### print

```
TileShopCLI print <project> [--log <file>]
```

Prints each project node, depth-first, as `<name>: Type '<type>'; Resource Key '<key>'`. Use it to find the keys for `export` and `import`.

```
> TileShopCLI print FF2project.xml
FF2project: Type 'ImageProject'; Resource Key ''
FF2: Type 'FileDataSource'; Resource Key '/FF2'
Monsters: Type 'ResourceFolder'; Resource Key '/Monsters'
D1 Raven: Type 'ScatteredArranger'; Resource Key '/Monsters/D1 Raven'
...
```

### export

```
TileShopCLI export <project> <directory> <keys>... [--overwrite] [--log <file>]
```

Exports each key, in order, to `<directory>/<project path>.png`.

| Option | Effect |
|---|---|
| `--overwrite` | Replace PNGs that already exist. Without it, an existing PNG is skipped, and the skip is not a failure. |
| `--log <file>` | See [Logging](#logging). |

A key that is not in the project, is not a scattered arranger, reads from a missing data file, or cannot be written is reported and counted as failed; the export continues with the next key. After all keys, the run exits with -7 if any key failed and 0 otherwise. Export never writes to data files or the project file.

```
> TileShopCLI export FF2project.xml out "/Monsters/D1 Raven" /Nope
Exporting '/Monsters/D1 Raven' to 'out\Monsters\D1 Raven.png'...Completed successfully
Exporting '/Nope'...Resource key not found in project
Operation failed due to an export error
```

### exportall

```
TileShopCLI exportall <project> <directory> [--overwrite] [--log <file>]
```

Exports every scattered arranger in the project, depth-first, with the same options, messages and exit codes as `export`.

```
TileShopCLI exportall FF2project.xml out --overwrite
```

### import

```
TileShopCLI import <project> <directory> <keys>... [options]
```

Imports `<directory>/<key>.png` into each key, in order, and writes the pixels to the project's data files (usually the ROM) as soon as each arranger succeeds. The project file is never changed. Back up your data files, or import into a copy, before importing.

The import stops at the first arranger that fails and exits with -6. Arrangers imported before it stay written. An arranger fails when:

- the key is not in the project or is not a scattered arranger (unless `-r`),
- the arranger is read-only (see [Read-only arrangers and data files](#read-only-arrangers-and-data-files)),
- it reads from a data file that is missing,
- the PNG does not exist (unless `-f`) or cannot be loaded,
- a color in the PNG has no match in the arranger's palette; nothing is written for that arranger.

The PNG's top-left pixel lands on the arranger's top-left pixel. A smaller image leaves the pixels it does not cover unchanged, and a larger one is cropped.

| Option | Effect |
|---|---|
| `-f` | Skip arrangers whose PNG does not exist instead of failing. A missing data file still fails. |
| `-r` | Skip keys that are not scattered arrangers in the project instead of failing. |
| `--match <exact\|nearest\|nearestrgb>` | How PNG colors are matched to palette entries for indexed arrangers. Default `exact`. |
| `--max-distance <n>` | With `nearest` or `nearestrgb`, treat colors farther than `n` from every palette entry as unmatched. Must not be negative. |
| `--transparent-index0` | Map fully transparent pixels to palette index 0 without color matching. |
| `--log <file>` | See [Logging](#logging). |

Color matching uses each pixel's own palette, limited to the entries the codec can store:

- `exact` matches only an identical RGBA color.
- `nearest` takes the perceptually closest entry (CIE94 ΔE in Lab space), ignoring alpha.
- `nearestrgb` takes the closest entry by red-mean weighted RGB distance, ignoring alpha.

`--max-distance` is measured in the chosen strategy's distance, and giving it with `exact` matching is an argument error (-3). `--match`, `--max-distance` and `--transparent-index0` do not affect direct-color arrangers, which take the PNG's colors as they are.

Each successful arranger prints `Completed successfully (<summary>)`, for example `(1,024 of 4,096 pixels change · 2 colors substituted (37 pixels))`. When colors are unmatched, the summary is printed with the unmatched counts instead and the import fails.

```
TileShopCLI import FF2project.xml out "/Monsters/D1 Raven" --match nearest --max-distance 5
```

### importall

```
TileShopCLI importall <project> <directory> [options]
```

Imports every scattered arranger in the project, depth-first, from `<directory>/<project path>.png`, with the same options, stopping rule and exit codes as `import`. `-r` is accepted but has no effect, since every arranger `importall` visits exists. Arrangers that are read-only because of their codec are skipped; see below.

```
TileShopCLI importall FF2project.xml out -f
```

## Read-only arrangers and data files

An arranger is read-only when a codec it uses can decode but not encode (only plugin codecs can be decode-only), or when it reads from a data file that is read-only on disk (file attribute or permissions). Read-only arrangers export normally.

| Case | `import` | `importall` |
|---|---|---|
| Codec cannot encode | Fails: `Arranger is read-only because it <reason>` (-6) | Skipped: `Skipped: arranger is read-only (<reason>)`; the exit code is unaffected |
| Data file is read-only | Fails (-6) | Fails (-6) |

`importall` skips decode-only arrangers because they can never be written, so a full import should not fail on them. A read-only data file is treated as an environment problem to fix, not something to skip.

## Plugins

The CLI loads plugin codecs from the `_plugins` folder next to the executable, the same way TileShop does. Each plugin goes in its own subfolder named after its DLL: `_plugins/<Name>/<Name>.dll`. No plugins ship with the CLI; create the folder when you add one. Projects that use a plugin codec need the same plugin installed for the CLI.

A plugin that fails to load is printed as a warning and does not change the exit code. If the project uses a codec that did not load, opening it fails with -5.

## Logging

Messages go to standard output. Warnings and errors are also appended, timestamped, to a log file:

- By default, `errorlogCLI<yyyyMM>.txt` in the application folder, a new file each month.
- With `--log <file>`, exactly that file, resolved against the current directory.

Per-key messages and project-open errors go to standard output only. If the log file cannot be written, the run continues as if it had been.

## Exit codes

| Code | Meaning |
|---|---|
| 0 | Success, including help and version |
| -2 | An unexpected exception; the message and stack trace are printed |
| -3 | Invalid arguments: unknown verb or option, missing argument, bad option value; the errors and the verb's help are printed |
| -4 | The TileShop environment could not be loaded (an essential file next to the executable is missing or invalid) |
| -5 | The project could not be opened or validated, including a project saved by a newer TileShop; each reason is printed |
| -6 | An import failed |
| -7 | An export failed for at least one key |

Startup problems that are not essential, such as a bad codec file or plugin, print as warnings and leave the exit code unchanged.
