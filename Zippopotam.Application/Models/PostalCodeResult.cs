namespace Zippopotam.Application.Models;

/// <summary>
///
/// </summary>
public record PostalCodeResult(
    string CountryCode,
    string Country,
    string PostalCode,
    string PlaceName,
    string? State,
    decimal Latitude,
    decimal Longitude);
