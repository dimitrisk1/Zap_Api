using Microsoft.EntityFrameworkCore;
using Zippopotam.Application.Interfaces;
using Zippopotam.Domain.Entities;

namespace Zippopotam.Infrastructure.Persistence;

/// <summary>
///
/// </summary>
public class PostalCodeRepository : IPostalCodeRepository
{
    private readonly AppDbContext _dbContext;

    public PostalCodeRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<PostalCode?> GetAsync(string countryCode, string postalCode, CancellationToken cancellationToken = default)
    {
        return _dbContext.PostalCodes
            .Include(p => p.Country)
            .FirstOrDefaultAsync(
                p => p.Country!.TwoLetterCode == countryCode && p.Code == postalCode,
                cancellationToken);
    }

    public Task<Country?> GetCountryByCodeAsync(string countryCode, CancellationToken cancellationToken = default)
    {
        return _dbContext.Countries
            .FirstOrDefaultAsync(c => c.TwoLetterCode == countryCode, cancellationToken);
    }

    public async Task<Country> GetOrCreateCountryAsync(string countryCode, string countryName, CancellationToken cancellationToken = default)
    {
        var existing = await GetCountryByCodeAsync(countryCode, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var country = new Country
        {
            TwoLetterCode = countryCode,
            Name = countryName,
            CreatedAt = DateTime.UtcNow,
        };

        _dbContext.Countries.Add(country);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return country;
        }
        catch (DbUpdateException)
        {
            _dbContext.Entry(country).State = EntityState.Detached;

            existing = await GetCountryByCodeAsync(countryCode, cancellationToken);
            if (existing is null)
            {
                throw;
            }

            return existing;
        }
    }

    public async Task<PostalCode> UpsertAsync(PostalCode postalCode, CancellationToken cancellationToken = default)
    {
        var existing = await FindAsync(postalCode.CountryId, postalCode.Code, cancellationToken);

        if (existing is null)
        {
            _dbContext.PostalCodes.Add(postalCode);

            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
                return postalCode;
            }
            catch (DbUpdateException)
            {
                _dbContext.Entry(postalCode).State = EntityState.Detached;

                existing = await FindAsync(postalCode.CountryId, postalCode.Code, cancellationToken);
                if (existing is null)
                {
                    throw;
                }
            }
        }

        existing.PlaceName = postalCode.PlaceName;
        existing.State = postalCode.State;
        existing.Latitude = postalCode.Latitude;
        existing.Longitude = postalCode.Longitude;
        existing.UpdatedAt = postalCode.UpdatedAt;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return existing;
    }

    private Task<PostalCode?> FindAsync(int countryId, string code, CancellationToken cancellationToken)
    {
        return _dbContext.PostalCodes
            .FirstOrDefaultAsync(p => p.CountryId == countryId && p.Code == code, cancellationToken);
    }

    public async Task<IReadOnlyList<PostalCode>> GetPageAsync(int skip, int take, CancellationToken cancellationToken = default)
    {
        return await _dbContext.PostalCodes
            .Include(p => p.Country)
            .OrderBy(p => p.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
