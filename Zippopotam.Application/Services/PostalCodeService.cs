namespace Zippopotam.Application.Services;

using Zippopotam.Domain.Entities;
using Zippopotam.Application.Models;
using Zippopotam.Application.Interfaces;

/// <summary>
/// 
+/// </summary>
public class PostalCodeService : IPostalCodeService
{
    private readonly IPostalCodeProvider _provider;
    private readonly IPostalCodeRepository _repository;
    private readonly TimeProvider _timeProvider;

    public PostalCodeService(
        IPostalCodeProvider provider,
        IPostalCodeRepository repository,
        TimeProvider timeProvider)
    {
        _provider = provider;
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<PostalCodeResult?> ResolveAsync(string countryCode, string postalCode, CancellationToken cancellationToken = default)
    {
        countryCode = countryCode.Trim().ToUpperInvariant();
        postalCode = postalCode.Trim();

        var stored = await _repository.GetAsync(countryCode, postalCode, cancellationToken);
        if (stored is not null)
        {
            return MapToResult(countryCode, stored.Country?.Name ?? string.Empty, stored);
        }

        var external = await _provider.GetAsync(countryCode, postalCode, cancellationToken);
        if (external is null)
        {
            return null;
        }

        var country = await _repository.GetOrCreateCountryAsync(countryCode, external.CountryName, cancellationToken);

        var entity = MapToEntity(country.Id, postalCode, external, _timeProvider);
        var persisted = await _repository.UpsertAsync(entity, cancellationToken);

        return MapToResult(countryCode, country.Name, persisted);
    }

    internal static PostalCode MapToEntity(int countryId, string postalCode, ExternalPostalCode external, TimeProvider timeProvider)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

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
            entity.PlaceName,
            entity.State,
            entity.Latitude,
            entity.Longitude);
    }
}
