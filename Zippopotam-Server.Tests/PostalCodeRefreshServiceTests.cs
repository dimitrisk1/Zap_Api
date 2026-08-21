using Microsoft.Extensions.Time.Testing;
using Xunit;
using Zippopotam.Application.Models;
using Zippopotam.Domain.Entities;
using Zippopotam.Infrastructure.BackgroundJobs;

namespace Zippopotam_Server.Tests;

public class PostalCodeRefreshServiceTests
{
    private static PostalCode BuildEntity() => new()
    {
        PlaceName = "Beverly Hills",
        State = "CA",
        Latitude = 34.0901m,
        Longitude = -118.4065m,
        CreatedAt = DateTime.UtcNow.AddDays(-1),
        UpdatedAt = DateTime.UtcNow.AddDays(-1),
    };

    private static ExternalPostalCode BuildMatchingExternal() =>
        new("US", "United States", "90210", "Beverly Hills", "CA", 34.0901m, -118.4065m);

    [Fact]
    public void ApplyChangesIfDifferent_WhenNothingChanged_ReturnsFalseAndLeavesUpdatedAtAlone()
    {
        var entity = BuildEntity();
        var originalUpdatedAt = entity.UpdatedAt;
        var timeProvider = new FakeTimeProvider(DateTimeOffset.Parse("2026-08-21T12:00:00Z"));

        var changed = PostalCodeRefreshService.ApplyChangesIfDifferent(entity, BuildMatchingExternal(), timeProvider);

        Assert.False(changed);
        Assert.Equal(originalUpdatedAt, entity.UpdatedAt);
    }

    [Theory]
    [InlineData("place")]
    [InlineData("state")]
    [InlineData("latitude")]
    [InlineData("longitude")]
    public void ApplyChangesIfDifferent_WhenAFieldDiffers_UpdatesEntityAndStampsCurrentTime(string differingField)
    {
        var entity = BuildEntity();
        var external = BuildMatchingExternal();
        external = differingField switch
        {
            "place" => external with { PlaceName = "Los Angeles" },
            "state" => external with { State = "California" },
            "latitude" => external with { Latitude = 34.1234m },
            "longitude" => external with { Longitude = -118.9999m },
            _ => throw new ArgumentOutOfRangeException(nameof(differingField)),
        };
        var timeProvider = new FakeTimeProvider(DateTimeOffset.Parse("2026-08-21T12:00:00Z"));

        var changed = PostalCodeRefreshService.ApplyChangesIfDifferent(entity, external, timeProvider);

        Assert.True(changed);
        Assert.Equal(external.PlaceName, entity.PlaceName);
        Assert.Equal(external.State, entity.State);
        Assert.Equal(external.Latitude, entity.Latitude);
        Assert.Equal(external.Longitude, entity.Longitude);
        Assert.Equal(timeProvider.GetUtcNow().UtcDateTime, entity.UpdatedAt);
    }
}
