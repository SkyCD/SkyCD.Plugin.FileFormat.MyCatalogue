[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.FileFormat.MyCatalogue?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.FileFormat.MyCatalogue?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.MyCatalogue/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.FileFormat.MyCatalogue/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.MyCatalogue/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.FileFormat.MyCatalogue/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.MyCatalogue/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# MyCatalogue Fileformats (readonly)

This plugin lets SkyCD open catalogs made by [MyCatalogue](https://sourceforge.net/projects/mycataloque/),
an old free program for [Windows](https://www.microsoft.com/en-us/windows) that keeps one file
listing everything you had catalogued. With it installed, those catalog files appear in SkyCD as an
ordinary catalog: you can browse the drives and discs it recorded, search for entries, and see the
details MyCatalogue stored, such as sizes, dates and checksums. Opening is read-only: SkyCD never
changes the original file and cannot save this catalog format back.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "MyCatalogue Fileformats (readonly)" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.FileFormat.MyCatalogue.<version>.nupkg` from the
   [releases page](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.MyCatalogue/releases).
2. A `.nupkg` file is a ZIP archive: extract it and copy the files from `lib/net10.0/` (the plugin
   assembly, its `.deps.json`, and the Access reader library `UCanAccess.File.dll` it needs) into a
   new folder under your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**). The
   package carries no copy of the SkyCD SDK assembly, because SkyCD provides that one itself.
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

The same package is published to the SkyCD GitHub Packages feed, and the marketplace feed lists
every released version, so the marketplace route is the simplest one.

## Opening a catalog

Choose **File → Open…** (`Ctrl+O`), set the file type list to **MyCatalogue catalog (\*.mdb)** or
**All supported files**, and pick a catalog file, for example `catalog.mdb`. SkyCD loads it as a
catalog. The plugin adds no settings page and no window of its own.

## What this plugin supports

Imported from each MyCatalogue catalog:

- **Groups**: each MyCatalogue group becomes a folder, for example `Music`.
- **Recorded drives and discs**: each becomes a top level entry named after the disc, for example
  `Greatest Hits CD`.
- **Folders and files** on those discs, with the names and sizes MyCatalogue recorded.
- **Stored details** on Properties (`Alt+Enter`). A file entry carries `DateCreated` and
  `DateModified` when the database stored them, plus `CRC32` as eight hexadecimal characters when
  MyCatalogue had calculated a checksum and `MyCatalogueCrc32Calculated` saying whether it had. A
  disc entry carries `SerialNumber`, the recorded counts in `MyCatalogueDirectories`,
  `MyCatalogueFiles` and `MyCatalogueBytes`, `MyCatalogueDiskType`, `MyCatalogueDriveNumber`, and
  `MyCatalogueGroupName` when the disc sat inside a group. `SourceTable` and `SourceId` name the
  table and row the entry came from, which helps when you compare the import with the original
  program.

Not supported:

- **Saving back**: SkyCD cannot write or export this format; the original file is never changed.
- **Other schema versions**: only MyCatalogue schema version 1.2 imports.
- **Files over 2 GiB**.
- **Broken records**: a file whose parent folder is missing, or two rows with the same ID, produces
  an error message instead of a half imported catalog.

## License

[MIT](LICENSE). Bundled dependencies retain their own licenses:

- [JustyBase.UCanAccess.File](third-party-licenses/JustyBase.UCanAccess.File) (Apache-2.0)

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.MyCatalogue/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK, at the version pinned in `global.json`. The plugin and
  its tests build from the published `SkyCD.SDK` and `SkyCD.Testing` packages, so no SkyCD checkout
  is needed. Restore needs access to the SkyCD GitHub Packages feed configured in `NuGet.Config`.
- Build and test. The repository has no solution file, so build the projects directly:

      dotnet build src/SkyCD.Plugin.FileFormat.MyCatalogue/SkyCD.Plugin.FileFormat.MyCatalogue.csproj -c Release
      dotnet test tests/SkyCD.Plugin.FileFormat.MyCatalogue.Tests/SkyCD.Plugin.FileFormat.MyCatalogue.Tests.csproj -c Release

  The tests write their own synthetic `.mdb` files, so running them needs no MyCatalogue
  installation.