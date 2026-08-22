namespace Zippopotam.Application.Services;

using Zippopotam.Application.Exceptions;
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
        countryCode = CountryCodes.Normalize(countryCode);
        postalCode = postalCode.Trim();

        if (_cache.TryGet(countryCode, postalCode, out var cached))
        {
            return cached;
        }

        PostalCodeResult? result;
        try
        {
            result = await _inner.ResolveAsync(countryCode, postalCode, cancellationToken);
        }
        catch (PostalCodeProviderUnavailableException)
        {
            return null;
        }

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
