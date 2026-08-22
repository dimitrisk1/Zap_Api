using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using Zippopotam.Application.Exceptions;
using Zippopotam.Infrastructure.ExternalApi;

namespace Zippopotam_Server.Tests;

public class ZippopotamApiClientTests
{
    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;

        public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(_respond(request));
    }

    private sealed class ThrowingHandler : HttpMessageHandler
    {
        private readonly Exception _exception;

        public ThrowingHandler(Exception exception) => _exception = exception;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => throw _exception;
    }

    private static ZippopotamApiClient BuildClient(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.zippopotam.us/") };
        return new ZippopotamApiClient(httpClient, NullLogger<ZippopotamApiClient>.Instance);
    }

    [Fact]
    public async Task GetAsync_WhenProviderReturns404_ReturnsNull()
    {
        var client = BuildClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound)));

        var result = await client.GetAsync("US", "00000");

        Assert.Null(result);
    }

    [Fact]
    public async Task GetAsync_WhenProviderReturnsValidPayload_MapsToExternalPostalCode()
    {
        const string json = """
            {
              "post code": "90210",
              "country": "United States",
              "country abbreviation": "US",
              "places": [
                {
                  "place name": "Beverly Hills",
                  "state": "California",
                  "state abbreviation": "CA",
                  "latitude": "34.0901",
                  "longitude": "-118.4065"
                }
              ]
            }
            """;

        var client = BuildClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
        }));

        var result = await client.GetAsync("US", "90210");

        Assert.NotNull(result);
        Assert.Equal("Beverly Hills", result!.PlaceName);
        Assert.Equal(34.0901m, result.Latitude);
        Assert.Equal(-118.4065m, result.Longitude);
    }

    [Fact]
    public async Task GetAsync_WhenHttpRequestExceptionOccurs_ThrowsProviderUnavailableRatherThanReturningNull()
    {
        var client = BuildClient(new ThrowingHandler(new HttpRequestException("connection refused")));

        await Assert.ThrowsAsync<PostalCodeProviderUnavailableException>(() => client.GetAsync("US", "90210"));
    }
}
