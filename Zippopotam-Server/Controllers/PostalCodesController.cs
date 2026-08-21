using Microsoft.AspNetCore.Mvc;
using Zippopotam.Application.Interfaces;
using Zippopotam.Application.Models;

namespace Zippopotam_Server.Controllers;

[ApiController]
[Route("api/postal-codes")]
public class PostalCodesController : ControllerBase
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
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PostalCodeResult>> Get(
        string countryCode,
        string postalCode,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(countryCode) || string.IsNullOrWhiteSpace(postalCode))
        {
            return BadRequest("Country code and postal code are required.");
        }

        var result = await _postalCodeService.ResolveAsync(countryCode, postalCode, cancellationToken);

        return result is null ? NotFound() : Ok(result);
    }
}
