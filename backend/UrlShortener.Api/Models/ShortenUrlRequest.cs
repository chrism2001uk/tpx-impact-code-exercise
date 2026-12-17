using System.ComponentModel.DataAnnotations;

namespace UrlShortener.Api.Models;

public class ShortenUrlRequest
{
    /// <summary>
    /// The destination URL to which the short URL will redirect.
    /// </summary>
    [Required(ErrorMessage = "fullUrl is required.")]
    [Url(ErrorMessage = "fullUrl must be a valid URL.")]
    public required string FullUrl { get; set; }

    /// <summary>
    /// An optional custom alias for the short URL. If omitted, an alias is generated automatically.
    /// Aliases must contain 2–64 letters, numbers, or hyphens. The alias "urls" is reserved.
    /// </summary>
    [StringLength(64, MinimumLength = 2)]
    [RegularExpression(@"^[A-Za-z0-9-]+$", ErrorMessage = "customAlias may only contain letters, numbers, and hyphens.")]
    public string? CustomAlias { get; set; }
}
