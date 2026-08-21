using System.Text.Json.Serialization;

namespace Zippopotam.Infrastructure.ExternalApi.DTOs;

/// <summary>
/// Raw response shape returned by the Zippopotam.us API.
/// </summary>
internal class ZippopotamResponse
{
    [JsonPropertyName("post code")]
    public string PostCode { get; set; } = string.Empty;

    [JsonPropertyName("country")]
    public string Country { get; set; } = string.Empty;

    [JsonPropertyName("country abbreviation")]
    public string CountryAbbreviation { get; set; } = string.Empty;

    [JsonPropertyName("places")]
    public List<ZippopotamPlace> Places { get; set; } = new();
}
