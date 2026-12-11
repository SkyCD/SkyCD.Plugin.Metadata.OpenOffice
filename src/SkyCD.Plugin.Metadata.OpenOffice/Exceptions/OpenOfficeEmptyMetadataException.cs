namespace SkyCD.Plugin.Metadata.OpenOffice.Exceptions;

public sealed class OpenOfficeEmptyMetadataException()
    : OpenOfficeDecodeException("the metadata entry is empty");
