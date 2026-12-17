namespace UrlShortener.Api.Models;

public class UrlListResponse
{
    /// <summary>
    /// The total number of shortened URLs.
    /// </summary>
    public required int TotalCount { get; set; }

    /// <summary>
    /// The requested page number.
    /// </summary>
    public required int Page { get; set; }

    /// <summary>
    /// The maximum number of URLs requested per page.
    /// </summary>
    public required int PageSize { get; set; }

    /// <summary>
    /// The shortened URLs in the requested page. Results are ordered newest first.
    /// An out-of-range page returns an empty collection.
    /// </summary>
    public required IEnumerable<UrlListItem> Items { get; set; }
}
