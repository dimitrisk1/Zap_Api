using Zippopotam.Domain.Entities;

namespace Zippopotam.Application.Interfaces;

public interface IPostalCodeRepository
{
    Task<PostalCode?> GetAsync(string countryCode, string postalCode, CancellationToken cancellationToken = default);

    Task<Country?> GetCountryByCodeAsync(string countryCode, CancellationToken cancellationToken = default);

    Task<Country> GetOrCreateCountryAsync(string countryCode, string countryName, CancellationToken cancellationToken = default);

    Task<PostalCode> UpsertAsync(PostalCode postalCode, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PostalCode>> GetPageAsync(int skip, int take, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
