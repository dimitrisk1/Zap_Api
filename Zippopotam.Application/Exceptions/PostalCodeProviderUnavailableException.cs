namespace Zippopotam.Application.Exceptions;

/// <summary>
///
/// </summary>
public class PostalCodeProviderUnavailableException : Exception
{
    public PostalCodeProviderUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
