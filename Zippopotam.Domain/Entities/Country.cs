namespace Zippopotam.Domain.Entities;

public class Country
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string TwoLetterCode { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public ICollection<PostalCode> PostalCodes { get; set; } = new List<PostalCode>();
}
