namespace Zippopotam.Application;

/// <summary>
///
/// </summary>
public static class CountryCodes
{
    public static string Normalize(string countryCode) => countryCode.Trim().ToUpperInvariant();

    public static List<string>? NormalizeMany(IReadOnlyList<string>? countryCodes)
    {
        if (countryCodes is null || countryCodes.Count == 0)
        {
            return null;
        }

        var normalized = countryCodes
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(Normalize)
            .Distinct()
            .ToList();

        return normalized.Count > 0 ? normalized : null;
    }
}
