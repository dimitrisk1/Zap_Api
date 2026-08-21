using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Zippopotam.Application.Interfaces;
using Zippopotam.Application.Models;

namespace Zippopotam_Server.Controllers;

[ApiController]
[Route("api/postal-codes")]
public partial class PostalCodesController : ControllerBase
{
    private readonly IPostalCodeService _postalCodeService;

    public PostalCodesController(IPostalCodeService postalCodeService)
    {
        _postalCodeService = postalCodeService;
    }

    /// <summary>
    ///
    /// </summary>
    [HttpGet("{countryCode}/{postalCode}")]
    [ProducesResponseType(typeof(PostalCodeResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PostalCodeResult>> Get(
        string countryCode,
        string postalCode,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(postalCode))
        {
            return BadRequest("Postal code is required.");
        }

        if (!TwoLetterCountryCode().IsMatch(countryCode.Trim()))
        {
            return BadRequest("Country code must be a 2-letter ISO code (e.g. 'US').");
        }

        var result = await _postalCodeService.ResolveAsync(countryCode, postalCode, cancellationToken);

        return result is null ? NotFound() : Ok(result);
    }

    [GeneratedRegex("^[A-Za-z]{2}$")]
    private static partial Regex TwoLetterCountryCode();
}
