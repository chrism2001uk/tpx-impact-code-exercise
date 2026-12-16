namespace UrlShortener.Api.Models;

public class ShortenUrlResponse
{
    public required string ShortUrl { get; set; }
    public required string Alias { get; set; }
    public required string FullUrl { get; set; }
}
