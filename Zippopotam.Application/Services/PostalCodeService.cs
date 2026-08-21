

namespace Zippopotam.Application.Services;

using Zippopotam.Domain.Entities;
using Zippopotam.Application.Models;
using Zippopotam.Application.Interfaces;

/// <summary>
///
/// </summary>
public class PostalCodeService : IPostalCodeService
{
    private readonly IPostalCodeCache _cache;
    private readonly IPostalCodeProvider _provider;
    private readonly IPostalCodeRepository _repository;

    public PostalCodeService(
        IPostalCodeCache cache,
        IPostalCodeProvider provider,
        IPostalCodeRepository repository)
    {
        _cache = cache;
        _provider = provider;
        _repository = repository;
    }

    public async Task<PostalCodeResult?> ResolveAsync(string countryCode, string postalCode, CancellationToken cancellationToken = default)
    {
        countryCode = countryCode.Trim().ToUpperInvariant();
        postalCode = postalCode.Trim();

        if (_cache.TryGet(countryCode, postalCode, out var cached))
        {
            return cached;
        }

        var stored = await _repository.GetAsync(countryCode, postalCode, cancellationToken);
        if (stored is not null)
        {
            var storedResult = MapToResult(countryCode, stored.Country?.Name ?? string.Empty, stored);
            _cache.Set(countryCode, postalCode, storedResult);
            return storedResult;
        }

        var external = await _provider.GetAsync(countryCode, postalCode, cancellationToken);
        if (external is null)
        {
            _cache.SetNotFound(countryCode, postalCode);
            return null;
        }

        var country = await _repository.GetOrCreateCountryAsync(countryCode, external.CountryName, cancellationToken);

        var entity = MapToEntity(country.Id, postalCode, external);
        var persisted = await _repository.UpsertAsync(entity, cancellationToken);

        var result = MapToResult(countryCode, country.Name, persisted);
        _cache.Set(countryCode, postalCode, result);
        return result;
    }

    internal static PostalCode MapToEntity(int countryId, string postalCode, ExternalPostalCode external)
    {
        var now = DateTime.UtcNow;

        return new PostalCode
        {
            UpdatedAt = now,
            CreatedAt = now,
            Code = postalCode,
            CountryId = countryId,
            State = external.State,
            Latitude = external.Latitude,
            Longitude = external.Longitude,
            PlaceName = external.PlaceName,
        };
    }

    internal static PostalCodeResult MapToResult(string countryCode, string countryName, PostalCode entity)
    {
        return new PostalCodeResult(
            countryCode,
            countryName,
            entity.Code,
            entity.State,
            entity.Latitude,
            entity.PlaceName,
            entity.Longitude);
    }
}
