namespace SkyCD.Plugin.Metadata.OpenOffice.Exceptions;

public sealed class OpenOfficeInvalidMetadataRootException()
    : OpenOfficeDecodeException("the metadata entry is not an OpenDocument metadata document");
