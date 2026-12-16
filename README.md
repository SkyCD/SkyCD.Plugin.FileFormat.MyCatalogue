[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.FileFormat.MyCatalogue?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.FileFormat.MyCatalogue?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.MyCatalogue/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.FileFormat.MyCatalogue/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.MyCatalogue/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.FileFormat.MyCatalogue/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.MyCatalogue/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# MyCatalogue

[MyCatalogue](https://sourceforge.net/projects/mycataloque/) is an old free program for
[Windows](https://www.microsoft.com/en-us/windows) that kept one file listing everything you had
catalogued: the hard drives and CDs it recorded, the folders and files on them with their sizes and
dates, and the groups you sorted your files into. It stored that list in a
[Microsoft Access](https://www.microsoft.com/en-us/microsoft-365/access) database file with the
`.mdb` extension, where the records sit in tables inside a single file. This plugin reads those
files, so the whole list appears in SkyCD as an ordinary catalog you can browse, search and open
entries in. Reading goes one way only: the database file is never changed, and SkyCD cannot save
this format back.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "MyCatalogue" in the marketplace and choose **Install**.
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

## Usage

1. Install the plugin as above. It adds no settings page and no window of its own; it does its work
   when you open a catalog file.
2. Choose **File → Open…** (`Ctrl+O`), set the file type list to **MyCatalogue catalog (\*.mdb)** or
   **All supported files**, and pick a database, for example `catalog.mdb`.
3. SkyCD loads it as a catalog. Every MyCatalogue group becomes a folder, for example `Music`. Each
   catalogued disc becomes a top level entry named after the disc, for example `Greatest Hits CD`,
   and the folders and files recorded on that disc sit underneath it with the names and sizes the
   database stored.
4. Select an entry and choose **Properties** (`Alt+Enter`). The Properties list shows what the
   database recorded for it. A file entry carries `DateCreated` and `DateModified` when the database
   stored them (for example `2021-02-03T04:05:06`), plus `CRC32` as eight hexadecimal characters
   when MyCatalogue had calculated a checksum for the file, and `MyCatalogueCrc32Calculated` saying
   whether it had. A disc entry carries `SerialNumber`, the recorded counts in
   `MyCatalogueDirectories`, `MyCatalogueFiles` and `MyCatalogueBytes`, `MyCatalogueDiskType`,
   `MyCatalogueDriveNumber`, and `MyCatalogueGroupName` when the disc sat inside a group.
   `SourceTable` and `SourceId` name the table and row the entry came from, which helps when you
   compare the import with the original program.
5. Choose **Find…** (`Ctrl+F`) and type part of a name, for example `readme.txt`. Tick **Search
   entire catalog** to search every catalogued disc instead of only the folder you have open.
6. Only MyCatalogue schema version 1.2 imports. A database written by a different version, a file
   over 2 GiB, or a record with a broken link (a file whose parent folder is missing, two rows with
   the same ID) produces an error message instead of a half imported catalog.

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

Licensed under [MIT](LICENSE). Bundled dependencies keep their own licenses.