namespace Zippopotam.Application.Services;

using Zippopotam.Application.Interfaces;
using Zippopotam.Application.Models;

/// <summary>
///
/// </summary>
public class CachingPostalCodeService : IPostalCodeService
{
    private readonly IPostalCodeCache _cache;
    private readonly IPostalCodeService _inner;

    public CachingPostalCodeService(IPostalCodeCache cache, IPostalCodeService inner)
    {
        _cache = cache;
        _inner = inner;
    }

    public async Task<PostalCodeResult?> ResolveAsync(string countryCode, string postalCode, CancellationToken cancellationToken = default)
    {
        countryCode = countryCode.Trim().ToUpperInvariant();
        postalCode = postalCode.Trim();

        if (_cache.TryGet(countryCode, postalCode, out var cached))
        {
            return cached;
        }

        var result = await _inner.ResolveAsync(countryCode, postalCode, cancellationToken);

        if (result is null)
        {
            _cache.SetNotFound(countryCode, postalCode);
        }
        else
        {
            _cache.Set(countryCode, postalCode, result);
        }

        return result;
    }
}
