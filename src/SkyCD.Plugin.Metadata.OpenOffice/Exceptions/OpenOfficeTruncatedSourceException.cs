using System;

namespace SkyCD.Plugin.Metadata.OpenOffice.Exceptions;

public sealed class OpenOfficeTruncatedSourceException(Exception innerException)
    : OpenOfficeDecodeException("the source ended before its reported length", innerException);
