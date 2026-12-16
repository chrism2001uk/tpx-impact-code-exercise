namespace UrlShortener.Api.Models;

public class UrlListResponse
{
    public required int TotalCount { get; set; }
    public required int Page { get; set; }
    public required int PageSize { get; set; }
    public required IEnumerable<UrlListItem> Items { get; set; }
}
