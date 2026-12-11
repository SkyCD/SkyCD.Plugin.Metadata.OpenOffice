using System;

namespace SkyCD.Plugin.Metadata.OpenOffice.Exceptions;

public sealed class OpenOfficeDocumentParseException(Exception innerException)
    : OpenOfficeDecodeException("the document structure could not be parsed", innerException);
