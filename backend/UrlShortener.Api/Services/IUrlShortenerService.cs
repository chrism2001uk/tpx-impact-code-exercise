using UrlShortener.Api.Models;

namespace UrlShortener.Api.Services;

public interface IUrlShortenerService
{
    Task<ShortenUrlResponse> ShortenAsync(ShortenUrlRequest request, string baseUrl);
    
    Task<string?> GetFullUrlAsync(string alias);
    
    Task<UrlListResponse> GetAllAsync(string baseUrl, int page, int pageSize);
    
    Task<bool> DeleteAsync(string alias);
}
