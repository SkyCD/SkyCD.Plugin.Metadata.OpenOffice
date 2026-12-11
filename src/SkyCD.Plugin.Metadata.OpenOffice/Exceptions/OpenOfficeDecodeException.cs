using System;

namespace SkyCD.Plugin.Metadata.OpenOffice.Exceptions;

/// <summary>
/// Exception thrown when a source claims to be an OpenOffice document but cannot be read.
/// </summary>
public abstract class OpenOfficeDecodeException : Exception
{
    private const string PredefinedMessage = "The OpenOffice document could not be read.";

    protected OpenOfficeDecodeException()
        : base(PredefinedMessage)
    {
    }

    protected OpenOfficeDecodeException(string details)
        : base($"{PredefinedMessage} Details: {details}")
    {
    }

    protected OpenOfficeDecodeException(string details, Exception innerException)
        : base($"{PredefinedMessage} Details: {details}", innerException)
    {
    }
}
