namespace SkyCD.Plugin.Metadata.OpenOffice.Exceptions;

public sealed class OpenOfficeEmptySourceException()
    : OpenOfficeDecodeException("the source is empty");
