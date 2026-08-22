using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Polly.CircuitBreaker;
using Polly.Timeout;
using Zippopotam.Application.Exceptions;
using Zippopotam.Application.Interfaces;
using Zippopotam.Application.Models;
using Zippopotam.Infrastructure.ExternalApi.DTOs;

namespace Zippopotam.Infrastructure.ExternalApi;

/// <summary>
///
/// </summary>
public class ZippopotamApiClient : IPostalCodeProvider
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ZippopotamApiClient> _logger;

    public ZippopotamApiClient(HttpClient httpClient, ILogger<ZippopotamApiClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<ExternalPostalCode?> GetAsync(string countryCode, string postalCode, CancellationToken cancellationToken = default)
    {
        var requestUri = $"{Uri.EscapeDataString(countryCode.ToLowerInvariant())}/{Uri.EscapeDataString(postalCode)}";

        try
        {
            using var response = await _httpClient.GetAsync(requestUri, cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            var payload = await response.Content.ReadFromJsonAsync<ZippopotamResponse>(cancellationToken);

            if (payload is null || payload.Places.Count == 0)
            {
                return null;
            }

            var place = payload.Places[0];

            var latitude = ParseCoordinate(place.Latitude);
            var longitude = ParseCoordinate(place.Longitude);
            if (latitude is null || longitude is null)
            {
                _logger.LogError(
                    "Zippopotam returned unparseable coordinates for {Country}/{Postal}: latitude='{Latitude}', longitude='{Longitude}'.",
                    countryCode, postalCode, place.Latitude, place.Longitude);
                return null;
            }

            return new ExternalPostalCode(
                payload.CountryAbbreviation,
                payload.Country,
                payload.PostCode,
                place.PlaceName,
                place.State,
                latitude.Value,
                longitude.Value);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException
            or TimeoutRejectedException or BrokenCircuitException)
        {
            _logger.LogWarning(ex, "Failed to fetch postal code {Country}/{Postal} from Zippopotam.", countryCode, postalCode);
            throw new PostalCodeProviderUnavailableException(
                $"Zippopotam provider was unavailable while resolving {countryCode}/{postalCode}.", ex);
        }
    }

    internal static decimal? ParseCoordinate(string value)
    {
        return decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }
}
