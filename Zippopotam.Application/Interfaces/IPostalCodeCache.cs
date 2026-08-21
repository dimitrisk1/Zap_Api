using Zippopotam.Application.Models;

namespace Zippopotam.Application.Interfaces;

public interface IPostalCodeCache
{
    bool TryGet(string countryCode, string postalCode, out PostalCodeResult? result);

    void Set(string countryCode, string postalCode, PostalCodeResult result);

    void SetNotFound(string countryCode, string postalCode);

    void Remove(string countryCode, string postalCode);
}
