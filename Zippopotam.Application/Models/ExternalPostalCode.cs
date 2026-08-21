namespace Zippopotam.Application.Models;

/// <summary>
/// 
/// </summary>
public record ExternalPostalCode(
    string CountryCode,
    string CountryName,
    string PostalCode,
    string PlaceName,
    string? State,
    decimal Latitude,
    decimal Longitude);
