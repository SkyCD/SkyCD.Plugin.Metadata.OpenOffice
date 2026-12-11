using System;

namespace SkyCD.Plugin.Metadata.OpenOffice.Exceptions;

public sealed class OpenOfficeMetadataXmlParseException(Exception innerException)
    : OpenOfficeDecodeException("the metadata entry is not well-formed XML", innerException);
