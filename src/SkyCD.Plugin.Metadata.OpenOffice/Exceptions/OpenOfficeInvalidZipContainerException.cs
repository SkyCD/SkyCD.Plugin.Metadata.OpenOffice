using System;

namespace SkyCD.Plugin.Metadata.OpenOffice.Exceptions;

public sealed class OpenOfficeInvalidZipContainerException(Exception innerException)
    : OpenOfficeDecodeException("the package is not a valid ZIP container", innerException);
