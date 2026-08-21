using Microsoft.Extensions.Caching.Memory;
using Zippopotam.Application.Interfaces;
using Zippopotam.Application.Models;

namespace Zippopotam.Infrastructure.Caching;

/// <summary>
/// In-memory cache for resolved postal codes.
/// </summary>
public class PostalCodeMemoryCache : IPostalCodeCache
{
    private static readonly TimeSpan Ttl = TimeSpan.FromHours(24);
    private static readonly TimeSpan NotFoundTtl = TimeSpan.FromMinutes(15);

    private readonly IMemoryCache _cache;

    public PostalCodeMemoryCache(IMemoryCache cache)
    {
        _cache = cache;
    }

    public bool TryGet(string countryCode, string postalCode, out PostalCodeResult? result)
    {
        return _cache.TryGetValue(BuildKey(countryCode, postalCode), out result);
    }

    public void Set(string countryCode, string postalCode, PostalCodeResult result)
    {
        _cache.Set(BuildKey(countryCode, postalCode), result, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = Ttl,
            Size = 1,
        });
    }

    public void SetNotFound(string countryCode, string postalCode)
    {
        _cache.Set<PostalCodeResult?>(BuildKey(countryCode, postalCode), null, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = NotFoundTtl,
            Size = 1,
        });
    }

    public void Remove(string countryCode, string postalCode)
    {
        _cache.Remove(BuildKey(countryCode, postalCode));
    }

    private static string BuildKey(string countryCode, string postalCode)
        => $"postal:{countryCode.ToUpperInvariant()}:{postalCode.ToUpperInvariant()}";
}
