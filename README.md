[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.Metadata.OpenOffice?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.Metadata.OpenOffice?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.OpenOffice/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.Metadata.OpenOffice/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.OpenOffice/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.Metadata.OpenOffice/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.OpenOffice/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# OpenOffice Document Metadata

When SkyCD indexes documents from [OpenOffice](https://www.openoffice.org/) or
[LibreOffice](https://www.libreoffice.org/), this plugin reads what each file says about itself: the
title, author, subject, keywords, creation and modification dates, word and page counts, and the
application that saved it. It also picks up the thumbnail preview the document embeds, so SkyCD can
show a small picture next to the entry. Everything is read locally from the file you already own, so
there is no online lookup and no account.

Supported formats: [OpenDocument](https://en.wikipedia.org/wiki/OpenDocument) documents
(`.odt`, `.ods`, `.odp`, `.odg`, `.odb`, `.odf`, `.odi` and their templates) and legacy
[OpenOffice.org XML](https://www.openoffice.org/xml/) documents (`.sxw`, `.sxc`, `.sxi`, `.sxd`,
`.sxm` and their templates).

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "OpenOffice Document Metadata" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

Version 0.1.4 and newer need SkyCD 3.0.0 or newer.

### Manual installation

1. Download the latest `SkyCD.Plugin.Metadata.OpenOffice.<version>.nupkg` from the
   [releases page](https://github.com/SkyCD/SkyCD.Plugin.Metadata.OpenOffice/releases).
2. A `.nupkg` file is a ZIP archive: extract it and copy the contents of its `lib/` folder into a
   new folder under your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**).
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

Releases also feed the marketplace:
[plugins.json manifest](https://skycd.github.io/SkyCD.Plugin.Metadata.OpenOffice/plugins.json)
and [NuGet service index](https://skycd.github.io/SkyCD.Plugin.Metadata.OpenOffice/index.json).

## Usage

The plugin adds no window of its own. It answers SkyCD's metadata collection, which runs while you
scan a folder, and the **Fill missing data…** wizard for files you select afterwards.

1. Scan or rescan the folder that holds your office documents, for example a folder containing
   `holiday-plan.odt`.
2. After the scan, each document's catalog entry carries the values the file provides: `Container`
   (`odf` or `openoffice`), `DocumentType` (`text`, `spreadsheet`, `presentation`, `graphics`,
   `formula`, `chart`, `image` or `database`, plus template variants), `Title`, `Author`, `Subject`,
   `Description`, `Keywords`, `Generator`, `Language`, `CreatedAt`, `ModifiedAt`, editing counts and
   time, and statistics such as `WordCount`, `PageCount`, `ParagraphCount`, `TableCount` and
   `SheetCount`. Only the fields a document actually contains are filled, so an empty field stays
   empty rather than being guessed.
3. A document that stores a thumbnail gets a preview picture in SkyCD, and the browser shows it
   next to the entry.
4. To fill an entry that was scanned before the plugin was installed, select the document and
   choose **Fill missing data…**. The wizard asks this plugin the same questions and writes the
   answers as ordinary catalog properties.

How the plugin treats unusual files:

- Password-protected documents are reported as protected. The plugin never asks for, guesses,
  stores or uses a password, and never decrypts a document.
- A damaged or unsupported document yields no values, and SkyCD records the failed read and keeps
  scanning, so one bad file never stops a folder.
- A document larger than the plugin's read limits (64 MB for the whole file) is declined before any
  byte is read; SkyCD's own size limit usually applies first.

## Contributing

- Report bugs and request features through
  [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.Metadata.OpenOffice/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK. This plugin builds entirely from the published
  `SkyCD.SDK` NuGet package, so no SkyCD source checkout is required; restore needs read access to
  the SkyCD GitHub Packages feed.
- Build and test:
  `dotnet build src/SkyCD.Plugin.Metadata.OpenOffice/SkyCD.Plugin.Metadata.OpenOffice.csproj -c Release`
  and
  `dotnet test tests/SkyCD.Plugin.Metadata.OpenOffice.Tests/SkyCD.Plugin.Metadata.OpenOffice.Tests.csproj -c Release`.

## License

[MIT](LICENSE).