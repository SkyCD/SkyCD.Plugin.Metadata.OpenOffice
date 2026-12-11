namespace SkyCD.Plugin.Metadata.OpenOffice.Exceptions;

public sealed class OpenOfficeInvalidZipHeaderException()
    : OpenOfficeDecodeException("the source does not start with a ZIP container header");
