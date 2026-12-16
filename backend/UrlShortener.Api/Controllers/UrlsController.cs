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

    // POST /shorten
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

    // GET /urls
    [HttpGet("urls")]
    [ProducesResponseType(typeof(UrlListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAll([FromQuery] PaginationRequest paginationRequest)
    {
        var baseUrl = GetBaseUrl();
        var response = await _service.GetAllAsync(baseUrl, paginationRequest.Page, paginationRequest.PageSize);
        return Ok(response);
    }

    // GET /{alias}  — redirect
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

    // DELETE /{alias}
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

        return NoContent();
    }

    private string GetBaseUrl()
    {
        return $"{Request.Scheme}://{Request.Host}";
    }

    private ObjectResult Problem(string errorMessage, int statusCode)
    {
        _logger.LogError("Error: {ErrorMessage}", errorMessage);
        return Problem(detail: errorMessage, statusCode: statusCode);
    }
}
