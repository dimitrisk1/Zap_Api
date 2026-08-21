using Microsoft.Extensions.Time.Testing;
using Moq;
using Xunit;
using Zippopotam.Application.Interfaces;
using Zippopotam.Application.Models;
using Zippopotam.Application.Services;
using Zippopotam.Domain.Entities;

namespace Zippopotam_Server.Tests;

public class PostalCodeServiceTests
{
    private readonly Mock<IPostalCodeRepository> _repository = new();
    private readonly Mock<IPostalCodeProvider> _provider = new();
    private readonly FakeTimeProvider _timeProvider = new(DateTimeOffset.Parse("2026-08-21T12:00:00Z"));
    private readonly PostalCodeService _sut;

    public PostalCodeServiceTests()
    {
        _sut = new PostalCodeService(
            _provider.Object,
            _repository.Object,
            _timeProvider);
    }

    [Fact]
    public async Task ResolveAsync_WhenStoredInDatabase_ReturnsStoredResultWithoutCallingProvider()
    {
        var country = new Country { Id = 1, Name = "United States", TwoLetterCode = "US" };
        var stored = new PostalCode
        {
            Id = 10,
            CountryId = 1,
            Code = "90210",
            PlaceName = "Beverly Hills",
            State = "CA",
            Latitude = 34.0901m,
            Longitude = -118.4065m,
            Country = country,
        };
        _repository.Setup(r => r.GetAsync("US", "90210", It.IsAny<CancellationToken>()))
            .ReturnsAsync(stored);

        var result = await _sut.ResolveAsync("us", "90210");

        Assert.NotNull(result);
        Assert.Equal("Beverly Hills", result!.PlaceName);
        Assert.Equal("United States", result.Country);
        Assert.Equal("CA", result.State);
        Assert.Equal(34.0901m, result.Latitude);
        Assert.Equal(-118.4065m, result.Longitude);
        _provider.Verify(p => p.GetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ResolveAsync_OnDatabaseMiss_FetchesFromProviderAndPersistsWithCurrentTime()
    {
        _repository.Setup(r => r.GetAsync("US", "90210", It.IsAny<CancellationToken>()))
            .ReturnsAsync((PostalCode?)null);

        var external = new ExternalPostalCode("US", "United States", "90210", "Beverly Hills", "CA", 34.0901m, -118.4065m);
        _provider.Setup(p => p.GetAsync("US", "90210", It.IsAny<CancellationToken>()))
            .ReturnsAsync(external);

        var country = new Country { Id = 1, Name = "United States", TwoLetterCode = "US" };
        _repository.Setup(r => r.GetOrCreateCountryAsync("US", "United States", It.IsAny<CancellationToken>()))
            .ReturnsAsync(country);

        _repository.Setup(r => r.UpsertAsync(It.IsAny<PostalCode>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PostalCode p, CancellationToken _) => p);

        var result = await _sut.ResolveAsync("US", "90210");

        Assert.NotNull(result);
        Assert.Equal("Beverly Hills", result!.PlaceName);
        _repository.Verify(r => r.UpsertAsync(
            It.Is<PostalCode>(p =>
                p.CountryId == 1
                && p.Code == "90210"
                && p.PlaceName == "Beverly Hills"
                && p.CreatedAt == _timeProvider.GetUtcNow().UtcDateTime
                && p.UpdatedAt == _timeProvider.GetUtcNow().UtcDateTime),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ResolveAsync_WhenCountryIsUnknown_CreatesCountryAndPersistsPostalCode()
    {
        _repository.Setup(r => r.GetAsync("ZZ", "12345", It.IsAny<CancellationToken>()))
            .ReturnsAsync((PostalCode?)null);

        var external = new ExternalPostalCode("ZZ", "Unknownland", "12345", "Somewhere", null, 1.0m, 2.0m);
        _provider.Setup(p => p.GetAsync("ZZ", "12345", It.IsAny<CancellationToken>()))
            .ReturnsAsync(external);

        var newCountry = new Country { Id = 7, Name = "Unknownland", TwoLetterCode = "ZZ" };
        _repository.Setup(r => r.GetOrCreateCountryAsync("ZZ", "Unknownland", It.IsAny<CancellationToken>()))
            .ReturnsAsync(newCountry);

        _repository.Setup(r => r.UpsertAsync(It.IsAny<PostalCode>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PostalCode p, CancellationToken _) => p);

        var result = await _sut.ResolveAsync("ZZ", "12345");

        Assert.NotNull(result);
        Assert.Equal("Somewhere", result!.PlaceName);
        Assert.Equal("Unknownland", result.Country);
        _repository.Verify(r => r.UpsertAsync(
            It.Is<PostalCode>(p => p.CountryId == 7 && p.Code == "12345"),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ResolveAsync_WhenNotFoundAnywhere_ReturnsNullAndDoesNotPersist()
    {
        _repository.Setup(r => r.GetAsync("US", "00000", It.IsAny<CancellationToken>()))
            .ReturnsAsync((PostalCode?)null);
        _provider.Setup(p => p.GetAsync("US", "00000", It.IsAny<CancellationToken>()))
            .ReturnsAsync((ExternalPostalCode?)null);

        var result = await _sut.ResolveAsync("US", "00000");

        Assert.Null(result);
        _repository.Verify(r => r.UpsertAsync(It.IsAny<PostalCode>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
