namespace UrlShortener.Api.Models;

public class ShortenUrlResponse
{
    /// <summary>
    /// The complete short URL that redirects to the destination URL.
    /// </summary>
    public required string ShortUrl { get; set; }

    /// <summary>
    /// The alias used in the short URL.
    /// </summary>
    public required string Alias { get; set; }

    /// <summary>
    /// The original destination URL.
    /// </summary>
    public required string FullUrl { get; set; }
}
