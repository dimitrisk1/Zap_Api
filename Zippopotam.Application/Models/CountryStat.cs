namespace Zippopotam.Application.Models;

/// <summary>
/// 
/// </summary>
public class CountryStat
{
    public string CountryName { get; set; } = string.Empty;

    public int PostalCodesCount { get; set; }

    public DateTime? LastUpdated { get; set; }
}
