using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Zippopotam.Application.Interfaces;
using Zippopotam.Application.Models;
using Zippopotam.Domain.Entities;

namespace Zippopotam.Infrastructure.BackgroundJobs;

/// <summary>
///
/// </summary>
public class PostalCodeRefreshService : BackgroundService
{
    private const int BatchSize = 100;
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PostalCodeRefreshService> _logger;
    private readonly TimeProvider _timeProvider;

    public PostalCodeRefreshService(
        IServiceScopeFactory scopeFactory,
        ILogger<PostalCodeRefreshService> logger,
        TimeProvider timeProvider)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _timeProvider = timeProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                await RefreshAllAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Postal code refresh job failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RefreshAllAsync(CancellationToken cancellationToken)
    {
        var skip = 0;

        while (!cancellationToken.IsCancellationRequested)
        {
            using var scope = _scopeFactory.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IPostalCodeRepository>();
            var provider = scope.ServiceProvider.GetRequiredService<IPostalCodeProvider>();
            var cache = scope.ServiceProvider.GetRequiredService<IPostalCodeCache>();

            var batch = await repository.GetPageAsync(skip, BatchSize, cancellationToken);
            if (batch.Count == 0)
            {
                break;
            }

            var updatedCount = 0;

            foreach (var entity in batch)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var countryCode = entity.Country?.TwoLetterCode;
                if (string.IsNullOrEmpty(countryCode))
                {
                    continue;
                }

                var external = await provider.GetAsync(countryCode, entity.Code, cancellationToken);
                if (external is null)
                {
                    continue;
                }

                if (ApplyChangesIfDifferent(entity, external, _timeProvider))
                {
                    updatedCount++;
                    cache.Remove(countryCode, entity.Code);
                }
            }

            if (updatedCount > 0)
            {
                await repository.SaveChangesAsync(cancellationToken);
                _logger.LogInformation("Refreshed {Count} postal code(s) in batch starting at {Skip}.", updatedCount, skip);
            }

            if (batch.Count < BatchSize)
            {
                break;
            }

            skip += BatchSize;
        }
    }

    internal static bool ApplyChangesIfDifferent(PostalCode entity, ExternalPostalCode external, TimeProvider timeProvider)
    {
        var changed = entity.PlaceName != external.PlaceName
            || entity.State != external.State
            || entity.Latitude != external.Latitude
            || entity.Longitude != external.Longitude;

        if (!changed)
        {
            return false;
        }

        entity.PlaceName = external.PlaceName;
        entity.State = external.State;
        entity.Latitude = external.Latitude;
        entity.Longitude = external.Longitude;
        entity.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
        return true;
    }
}
