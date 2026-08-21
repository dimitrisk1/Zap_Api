using Moq;
using Xunit;
using Zippopotam.Application.Interfaces;
using Zippopotam.Application.Models;
using Zippopotam.Application.Services;
using Zippopotam.Domain.Entities;

namespace Zippopotam_Server.Tests;

public class PostalCodeServiceTests
{
    private readonly Mock<IPostalCodeCache> _cache = new();
    private readonly Mock<IPostalCodeRepository> _repository = new();
    private readonly Mock<IPostalCodeProvider> _provider = new();
    private readonly PostalCodeService _sut;

    public PostalCodeServiceTests()
    {
        _sut = new PostalCodeService(
            _cache.Object,
            _repository.Object,
            _provider.Object);
    }

    [Fact]
    public async Task ResolveAsync_ReturnsCachedResult_WithoutTouchingRepositoryOrProvider()
    {
        var cached = new PostalCodeResult("US", "United States", "90210", "Beverly Hills", "CA", 34.0901m, -118.4065m);
        SetupCacheHit("US", "90210", cached);

        var result = await _sut.ResolveAsync("us", "90210");

        Assert.Same(cached, result);
        _repository.Verify(r => r.GetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _provider.Verify(p => p.GetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ResolveAsync_OnCacheMiss_ReturnsStoredResultAndPopulatesCache()
    {
        SetupCacheMiss("US", "90210");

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

        var result = await _sut.ResolveAsync("US", "90210");

        Assert.NotNull(result);
        Assert.Equal("Beverly Hills", result!.PlaceName);
        Assert.Equal("United States", result.Country);
        _provider.Verify(p => p.GetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _cache.Verify(c => c.Set("US", "90210", It.Is<PostalCodeResult>(r => r.PlaceName == "Beverly Hills")), Times.Once);
    }

    [Fact]
    public async Task ResolveAsync_OnCacheAndDatabaseMiss_FetchesFromProviderAndPersists()
    {
        SetupCacheMiss("US", "90210");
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
            It.Is<PostalCode>(p => p.CountryId == 1 && p.Code == "90210" && p.PlaceName == "Beverly Hills"),
            It.IsAny<CancellationToken>()),
            Times.Once);
        _cache.Verify(c => c.Set("US", "90210", It.IsAny<PostalCodeResult>()), Times.Once);
    }

    [Fact]
    public async Task ResolveAsync_WhenCountryIsUnknown_CreatesCountryAndPersistsPostalCode()
    {
        SetupCacheMiss("ZZ", "12345");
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
        _cache.Verify(c => c.Set("ZZ", "12345", It.IsAny<PostalCodeResult>()), Times.Once);
    }

    [Fact]
    public async Task ResolveAsync_WhenNotFoundAnywhere_ReturnsNullAndNegativeCaches()
    {
        SetupCacheMiss("US", "00000");
        _repository.Setup(r => r.GetAsync("US", "00000", It.IsAny<CancellationToken>()))
            .ReturnsAsync((PostalCode?)null);
        _provider.Setup(p => p.GetAsync("US", "00000", It.IsAny<CancellationToken>()))
            .ReturnsAsync((ExternalPostalCode?)null);

        var result = await _sut.ResolveAsync("US", "00000");

        Assert.Null(result);
        _repository.Verify(r => r.UpsertAsync(It.IsAny<PostalCode>(), It.IsAny<CancellationToken>()), Times.Never);
        _cache.Verify(c => c.SetNotFound("US", "00000"), Times.Once);
    }

    [Fact]
    public async Task ResolveAsync_WhenNegativelyCached_ReturnsNullWithoutTouchingRepositoryOrProvider()
    {
        SetupCacheHit("US", "00000", null);

        var result = await _sut.ResolveAsync("us", "00000");

        Assert.Null(result);
        _repository.Verify(r => r.GetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _provider.Verify(p => p.GetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private void SetupCacheHit(string countryCode, string postalCode, PostalCodeResult? cached)
    {
        PostalCodeResult? cachedOrNull = cached;
        _cache.Setup(c => c.TryGet(countryCode, postalCode, out cachedOrNull)).Returns(true);
    }

    private void SetupCacheMiss(string countryCode, string postalCode)
    {
        PostalCodeResult? none = null;
        _cache.Setup(c => c.TryGet(countryCode, postalCode, out none)).Returns(false);
    }
}
