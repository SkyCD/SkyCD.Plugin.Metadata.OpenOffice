namespace SkyCD.Plugin.Metadata.OpenOffice.Exceptions;

public sealed class OpenOfficeEncryptedMetadataException()
    : OpenOfficeAuthenticationRequiredException("the metadata entry is encrypted");
