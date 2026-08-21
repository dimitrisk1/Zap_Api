using System.Text.Json.Serialization;

namespace Zippopotam.Infrastructure.ExternalApi.DTOs;

internal class ZippopotamPlace
{
    [JsonPropertyName("place name")]
    public string PlaceName { get; set; } = string.Empty;

    [JsonPropertyName("state")]
    public string? State { get; set; }

    [JsonPropertyName("state abbreviation")]
    public string? StateAbbreviation { get; set; }

    [JsonPropertyName("latitude")]
    public string Latitude { get; set; } = string.Empty;

    [JsonPropertyName("longitude")]
    public string Longitude { get; set; } = string.Empty;
}
