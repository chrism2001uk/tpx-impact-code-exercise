using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using UrlShortener.Api.Exceptions;
using UrlShortener.Api.Models;
using UrlShortener.Api.Services;

namespace UrlShortener.Api.Controllers;

[ApiController]
public class UrlsController : ControllerBase
{
    private readonly IUrlShortenerService _service;
    private readonly ILogger<UrlsController> _logger;

    public UrlsController(IUrlShortenerService service, ILogger<UrlsController> logger)
    {
        _service = service;
        _logger = logger;
    }

    /// <summary>
    /// Creates a short URL for the supplied destination URL.
    /// </summary>
    /// <param name="request">The destination URL and optional custom alias.</param>
    /// <response code="201">The short URL was created.</response>
    /// <response code="400">The destination URL or custom alias is invalid.</response>
    /// <response code="409">The requested custom alias is already in use.</response>
    /// <response code="500">An unexpected error occurred while creating the short URL.</response>
    [HttpPost("shorten")]
    [ProducesResponseType(typeof(ShortenUrlResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Shorten([FromBody] ShortenUrlRequest request)
    {
        try
        {
            var baseUrl = GetBaseUrl();
            var response = await _service.ShortenAsync(request, baseUrl);
            _logger.LogInformation("Short URL created for alias {Alias}", response.Alias);
            return Created(response.ShortUrl, response);
        }
        catch (InvalidAliasException ex)
        {
            return Problem(ex.Message, StatusCodes.Status400BadRequest);
        }
        catch (DuplicateAliasException ex)
        {
            return Problem(ex.Message, StatusCodes.Status409Conflict);
        }
    }

    /// <summary>
    /// Returns a paginated list of shortened URLs.
    /// </summary>
    /// <param name="page">The page number to return. Must be at least 1. Defaults to 1.</param>
    /// <param name="pageSize">The number of URLs per page. Must be between 1 and 100. Defaults to 10.</param>
    /// <response code="200">The requested page of shortened URLs, ordered newest first. An out-of-range page returns an empty list.</response>
    /// <response code="400">The page number or page size is outside the allowed range.</response>
    /// <response code="500">An unexpected error occurred while retrieving the URLs.</response>
    [HttpGet("urls")]
    [ProducesResponseType(typeof(UrlListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAll(
        [FromQuery(Name = "page")][Range(1, int.MaxValue)] int page = 1,
        [FromQuery(Name = "pageSize")][Range(1, 100)] int pageSize = 10)
    {
        var baseUrl = GetBaseUrl();
        var response = await _service.GetAllAsync(baseUrl, page, pageSize);
        return Ok(response);
    }

    /// <summary>
    /// Redirects to the destination URL associated with an alias.
    /// </summary>
    /// <param name="alias">The alias of the shortened URL.</param>
    /// <response code="302">Redirects to the destination URL.</response>
    /// <response code="404">No shortened URL exists for the supplied alias.</response>
    /// <response code="500">An unexpected error occurred while resolving the alias.</response>
    [HttpGet("{alias}")]
    [ProducesResponseType(StatusCodes.Status302Found)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RedirectToUrl(string alias)
    {
        var fullUrl = await _service.GetFullUrlAsync(alias);

        if (fullUrl is null)
        {
            return Problem($"No URL found for alias '{alias}'.", StatusCodes.Status404NotFound);
        }

        return Redirect(fullUrl);
    }

    /// <summary>
    /// Deletes the shortened URL associated with an alias.
    /// </summary>
    /// <param name="alias">The alias of the shortened URL to delete.</param>
    /// <response code="204">The shortened URL was deleted.</response>
    /// <response code="404">No shortened URL exists for the supplied alias.</response>
    /// <response code="500">An unexpected error occurred while deleting the shortened URL.</response>
    [HttpDelete("{alias}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(string alias)
    {
        var deleted = await _service.DeleteAsync(alias);

        if (!deleted)
        {
            return Problem($"No URL found for alias '{alias}'.", StatusCodes.Status404NotFound);
        }
        
        _logger.LogInformation("Short URL deleted for alias {Alias}", alias);
        return NoContent();
    }

    private string GetBaseUrl()
    {
        return $"{Request.Scheme}://{Request.Host}";
    }

    private ObjectResult Problem(string errorMessage, int statusCode)
    {
        _logger.LogDebug("Error: {ErrorMessage}", errorMessage);
        return Problem(detail: errorMessage, statusCode: statusCode);
    }
}
