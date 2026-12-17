namespace UrlShortener.Api.Models;

public class UrlListItem
{
    /// <summary>
    /// The alias used by the shortened URL.
    /// </summary>
    public required string Alias { get; set; }

    /// <summary>
    /// The original destination URL.
    /// </summary>
    public required string FullUrl { get; set; }

    /// <summary>
    /// The complete short URL that redirects to the destination URL.
    /// </summary>
    public required string ShortUrl { get; set; }
}
