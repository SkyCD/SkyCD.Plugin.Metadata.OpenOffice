using System;

namespace SkyCD.Plugin.Metadata.OpenOffice.Exceptions;

public sealed class OpenOfficeEncryptedMetadataReadException(Exception innerException)
    : OpenOfficeAuthenticationRequiredException("the encrypted metadata entry could not be read", innerException);
