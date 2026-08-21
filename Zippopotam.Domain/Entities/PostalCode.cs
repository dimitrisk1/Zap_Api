namespace Zippopotam.Domain.Entities;

public class PostalCode
{
    public int Id { get; set; }

    public int CountryId { get; set; }

    public string Code { get; set; } = string.Empty;

    public string PlaceName { get; set; } = string.Empty;

    public string? State { get; set; }

    public decimal Latitude { get; set; }

    public decimal Longitude { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public Country? Country { get; set; }
}
