using Zippopotam.Application.Models;

namespace Zippopotam.Application.Interfaces;

/// <summary>
/// Abstraction over an external postal-code lookup provider (e.g. Zippopotam.us).
/// </summary>
public interface IPostalCodeProvider
{
    Task<ExternalPostalCode?> GetAsync(string countryCode, string postalCode, CancellationToken cancellationToken = default);
}
