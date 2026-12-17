using System.ComponentModel.DataAnnotations;

namespace UrlShortener.Api.Models;

public class PaginationRequest
{
    /// <summary>
    /// The page number to return. Must be at least 1. Defaults to 1.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    /// <summary>
    /// The number of URLs per page. Must be between 1 and 100. Defaults to 10.
    /// </summary>
    [Range(1, 100)]
    public int PageSize { get; set; } = 10;
}
