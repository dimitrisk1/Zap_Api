using Zippopotam.Application.Models;

namespace Zippopotam.Application.Interfaces;

public interface IStatsService
{
    Task<IReadOnlyList<CountryStat>> GetCountryStatsAsync(IReadOnlyList<string>? countryCodes, CancellationToken cancellationToken = default);
}
