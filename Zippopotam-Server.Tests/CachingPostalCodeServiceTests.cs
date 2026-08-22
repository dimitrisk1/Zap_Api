using Moq;
using Xunit;
using Zippopotam.Application.Exceptions;
using Zippopotam.Application.Interfaces;
using Zippopotam.Application.Models;
using Zippopotam.Application.Services;

namespace Zippopotam_Server.Tests;

public class CachingPostalCodeServiceTests
{
    private readonly Mock<IPostalCodeCache> _cache = new();
    private readonly Mock<IPostalCodeService> _inner = new();
    private readonly CachingPostalCodeService _sut;

    public CachingPostalCodeServiceTests()
    {
        _sut = new CachingPostalCodeService(_cache.Object, _inner.Object);
    }

    [Fact]
    public async Task ResolveAsync_OnCacheHit_ReturnsCachedResultWithoutCallingInnerService()
    {
        var cached = new PostalCodeResult("US", "United States", "90210", "Beverly Hills", "CA", 34.0901m, -118.4065m);
        SetupCacheHit("US", "90210", cached);

        var result = await _sut.ResolveAsync("us", "90210");

        Assert.Same(cached, result);
        _inner.Verify(i => i.ResolveAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ResolveAsync_OnCacheMiss_DelegatesToInnerServiceAndPopulatesCache()
    {
        SetupCacheMiss("US", "90210");

        var resolved = new PostalCodeResult("US", "United States", "90210", "Beverly Hills", "CA", 34.0901m, -118.4065m);
        _inner.Setup(i => i.ResolveAsync("US", "90210", It.IsAny<CancellationToken>()))
            .ReturnsAsync(resolved);

        var result = await _sut.ResolveAsync("US", "90210");

        Assert.Same(resolved, result);
        _cache.Verify(c => c.Set("US", "90210", resolved), Times.Once);
        _cache.Verify(c => c.SetNotFound(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ResolveAsync_WhenInnerServiceFindsNothing_NegativeCachesAndReturnsNull()
    {
        SetupCacheMiss("US", "00000");
        _inner.Setup(i => i.ResolveAsync("US", "00000", It.IsAny<CancellationToken>()))
            .ReturnsAsync((PostalCodeResult?)null);

        var result = await _sut.ResolveAsync("US", "00000");

        Assert.Null(result);
        _cache.Verify(c => c.SetNotFound("US", "00000"), Times.Once);
        _cache.Verify(c => c.Set(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<PostalCodeResult>()), Times.Never);
    }

    [Fact]
    public async Task ResolveAsync_WhenInnerServiceThrowsProviderUnavailable_ReturnsNullWithoutCaching()
    {
        SetupCacheMiss("US", "90210");
        _inner.Setup(i => i.ResolveAsync("US", "90210", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new PostalCodeProviderUnavailableException("boom", new HttpRequestException()));

        var result = await _sut.ResolveAsync("US", "90210");

        Assert.Null(result);
        _cache.Verify(c => c.SetNotFound(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        _cache.Verify(c => c.Set(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<PostalCodeResult>()), Times.Never);
    }

    [Fact]
    public async Task ResolveAsync_WhenNegativelyCached_ReturnsNullWithoutCallingInnerService()
    {
        SetupCacheHit("US", "00000", null);

        var result = await _sut.ResolveAsync("us", "00000");

        Assert.Null(result);
        _inner.Verify(i => i.ResolveAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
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
