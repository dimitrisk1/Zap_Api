using Zippopotam.Application.Models;

namespace Zippopotam.Application.Interfaces;

public interface IPostalCodeService
{
    Task<PostalCodeResult?> ResolveAsync(string countryCode, string postalCode, CancellationToken cancellationToken = default);
}
