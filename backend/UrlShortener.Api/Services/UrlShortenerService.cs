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

    // List of reserved aliases that cannot be used for shortened URLs.
    // Note. Ideally move this into configuration and inject into the service.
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

        // Attempt to generate a unique alias, retrying up to maxAttempts to handle potential race conditions.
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

    public async Task<UrlListResponse> GetAllAsync(string baseUrl, int page, int pageSize)
    {
        // Use a transaction to ensure consistent reads during pagination.
        // Ensures no new entries are added or removed while counting and fetching the page.
        // Note: In a high-concurrency environment, this could affect performance, due to locking.
        await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var totalCount = await _db.ShortenedUrls.CountAsync();
        var offset = ((long)page - 1) * pageSize;  // Use long to prevent overflow for large page numbers
        var items = new List<UrlListItem>();

        // if offset is less than the totalCount, get the items for the current page, otherwise return an empty list
        if (offset < totalCount)
        {
            items = await _db.ShortenedUrls
                .AsNoTracking()
                .OrderByDescending(u => u.CreatedAt)
                .ThenByDescending(u => u.Id)
                .Skip((int)offset)
                .Take(pageSize)
                .Select(u => new UrlListItem
                {
                    Alias = u.Alias,
                    FullUrl = u.FullUrl,
                    ShortUrl = $"{baseUrl}/{u.Alias}"
                })
                .ToListAsync();
        }
        
        await transaction.CommitAsync();

        return new UrlListResponse
        {
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            Items = items
        };
    }

    public async Task<bool> DeleteAsync(string alias)
    {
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
        // Generates a random alias consisting of 8 alphanumeric characters.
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
