# OpenOffice Document Metadata for SkyCD

Read document properties, statistics, and available previews from office documents.

## Install and use

In SkyCD 3, open **Options → Plugins → Browse**, search for **OpenOffice Document Metadata**, and install it. Restart SkyCD to load the plugin.

## Supported formats

[OpenDocument](https://en.wikipedia.org/wiki/OpenDocument) and [legacy OpenOffice.org XML](https://www.openoffice.org/xml/).

## Run the tests

Run the test suite with the .NET 10 SDK and read access to the SkyCD GitHub Packages NuGet source.

    dotnet test tests/SkyCD.Plugin.Metadata.OpenOffice.Tests/SkyCD.Plugin.Metadata.OpenOffice.Tests.csproj -c Release

## License

[MIT](LICENSE). The [original SkyCD notice](NOTICE-SkyCD-BSD-2-Clause.txt) accompanies the extracted code.
