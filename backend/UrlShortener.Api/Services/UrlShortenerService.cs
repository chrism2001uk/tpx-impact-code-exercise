using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using UrlShortener.Api.Data;
using UrlShortener.Api.Exceptions;
using UrlShortener.Api.Models;

namespace UrlShortener.Api.Services;

public class UrlShortenerService : IUrlShortenerService
{
    private readonly AppDbContext _db;

    private static readonly HashSet<string> ReservedAliases = new(StringComparer.OrdinalIgnoreCase) 
    { 
        "urls" 
    };

    public UrlShortenerService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ShortenUrlResponse> ShortenAsync(ShortenUrlRequest request, string baseUrl)
    {
        const int maxAttempts = 5;
        var isCustomAlias = !string.IsNullOrWhiteSpace(request.CustomAlias);

        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            var alias = isCustomAlias ? request.CustomAlias!.Trim() : GenerateAlias();

            ValidateAlias(alias);

            if (isCustomAlias && await _db.ShortenedUrls.AnyAsync(u => u.Alias == alias))
            {
                throw new DuplicateAliasException($"The alias '{alias}' is already taken.");
            }

            var entry = new ShortenedUrl
            {
                Alias = alias,
                FullUrl = request.FullUrl
            };

            _db.ShortenedUrls.Add(entry);

            try
            {
                await _db.SaveChangesAsync();

                return new ShortenUrlResponse
                {
                    Alias = alias,
                    FullUrl = request.FullUrl,
                    ShortUrl = $"{baseUrl}/{alias}"
                };
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqliteException
                {
                    SqliteErrorCode: 19,           // SQLITE_CONSTRAINT
                    SqliteExtendedErrorCode: 2067  // SQLITE_CONSTRAINT_UNIQUE
                })
            {
                // CRITICAL: Detach the failed entity so EF Core doesn't try to re-insert 
                // the duplicate on the next loop iteration.
                _db.Entry(entry).State = EntityState.Detached;

                if (isCustomAlias)
                {
                    throw new DuplicateAliasException($"The alias '{alias}' is already taken.");
                }
            }
        }

        throw new InvalidOperationException("Failed to generate a unique alias after multiple attempts.");
    }

    public async Task<string?> GetFullUrlAsync(string alias)
    {
        var entry = await _db.ShortenedUrls
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Alias == alias);

        return entry?.FullUrl;
    }

    public async Task<IEnumerable<UrlListItem>> GetAllAsync(string baseUrl)
    {
        return await _db.ShortenedUrls
            .AsNoTracking()
            .OrderByDescending(u => u.CreatedAt)
            .Select(u => new UrlListItem
            {
                Alias = u.Alias,
                FullUrl = u.FullUrl,
                ShortUrl = $"{baseUrl}/{u.Alias}"
            })
            .ToListAsync();
    }

    public async Task<bool> DeleteAsync(string alias)
    {
        //method to delete a shortened url from the database based on the alias provided. It returns true if the deletion was successful, and false if no entry was found for the given alias.
        // It first queries the database for an entry with the specified alias. If found, it removes the entry and saves the changes to the database. If not found, it simply returns false.
        // The method uses asynchronous operations to ensure non-blocking database access, which is important for scalability and performance in web applications.
        // The use of AsNoTracking in the GetFullUrlAsync and GetAllAsync methods improves performance for read-only queries by not tracking the returned entities in the DbContext's change tracker.
        // The GenerateAlias and IsValidAlias methods are placeholders for the logic to generate a unique alias and validate the alias format, respectively. The actual implementation of these methods would depend on the specific requirements of the URL shortening service.

        ShortenedUrl? entry = await _db.ShortenedUrls.FirstOrDefaultAsync(u => u.Alias == alias);

        if (entry is null)
        {
            return false;
        }

        _db.ShortenedUrls.Remove(entry);
        await _db.SaveChangesAsync();

        return true;
    }

    // --- Private helpers ---

    private static string GenerateAlias()
    {
        return RandomNumberGenerator.GetString("abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789", 8);
    }

    private static void ValidateAlias(string alias)
    {
        if (alias.Length < 2 || 
            alias.Length > 64 ||
            !alias.All(c => char.IsLetterOrDigit(c) || c == '-'))
        {
            throw new InvalidAliasException("Alias may only contain letters, numbers, and hyphens (2–64 characters).");
        }

        // Reject reserved aliases, e.g. "urls" which is used for the API list endpoint.
        if (ReservedAliases.Contains(alias))
        {
            throw new InvalidAliasException("This alias is reserved.");
        }
    }
}
