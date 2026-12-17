using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Data;
using UrlShortener.Api.Exceptions;
using UrlShortener.Api.Models;
using UrlShortener.Api.Services;
using Xunit;

namespace UrlShortener.Tests;

public class UrlShortenerServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;
    private readonly UrlShortenerService _sut;
    private const string BaseUrl = "http://localhost:8080";

    public UrlShortenerServiceTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;
        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();
        _sut = new UrlShortenerService(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
        GC.SuppressFinalize(this);
    }

    // --- ShortenAsync ---

    [Fact]
    public async Task ShortenAsync_WithValidUrl_ReturnsShortUrl()
    {
        var request = new ShortenUrlRequest { FullUrl = "https://example.com/very/long/path" };

        var result = await _sut.ShortenAsync(request, BaseUrl);

        result.ShortUrl.Should().StartWith(BaseUrl + "/");
        result.FullUrl.Should().Be(request.FullUrl);
        result.Alias.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task ShortenAsync_WithCustomAlias_UsesProvidedAlias()
    {
        var request = new ShortenUrlRequest
        {
            FullUrl = "https://example.com",
            CustomAlias = "my-alias"
        };

        var result = await _sut.ShortenAsync(request, BaseUrl);

        result.Alias.Should().Be("my-alias");
        result.ShortUrl.Should().Be($"{BaseUrl}/my-alias");
    }

    [Fact]
    public async Task ShortenAsync_WithDuplicateAlias_ThrowsDuplicateAliasException()
    {
        var request = new ShortenUrlRequest
        {
            FullUrl = "https://example.com",
            CustomAlias = "duplicate"
        };
        await _sut.ShortenAsync(request, BaseUrl);

        var secondRequest = new ShortenUrlRequest
        {
            FullUrl = "https://another.com",
            CustomAlias = "duplicate"
        };

        await _sut.Invoking(s => s.ShortenAsync(secondRequest, BaseUrl))
            .Should().ThrowAsync<DuplicateAliasException>()
            .WithMessage("*duplicate*");
    }

    [Theory]
    [InlineData("a")]          // too short (1 char)
    [InlineData("this-alias-is-way-too-long-to-be-accepted-by-the-service-because-it-exceeds-64-characters")]
    [InlineData("bad alias")]  // contains space
    [InlineData("bad/alias")]  // contains slash
    [InlineData("urls")]       // reserved alias
    public async Task ShortenAsync_WithInvalidAlias_ThrowsInvaldAliasException(string alias)
    {
        var request = new ShortenUrlRequest
        {
            FullUrl = "https://example.com",
            CustomAlias = alias
        };

        await _sut.Invoking(s => s.ShortenAsync(request, BaseUrl))
            .Should().ThrowAsync<InvalidAliasException>();
    }

    [Fact]
    public async Task ShortenAsync_GeneratesUniqueAliasEachTime()
    {
        var r1 = await _sut.ShortenAsync(new ShortenUrlRequest { FullUrl = "https://one.com" }, BaseUrl);
        var r2 = await _sut.ShortenAsync(new ShortenUrlRequest { FullUrl = "https://two.com" }, BaseUrl);

        r1.Alias.Should().NotBe(r2.Alias);
    }

    // --- GetFullUrlAsync ---

    [Fact]
    public async Task GetFullUrlAsync_WithExistingAlias_ReturnsFullUrl()
    {
        await _sut.ShortenAsync(new ShortenUrlRequest
        {
            FullUrl = "https://example.com",
            CustomAlias = "test-alias"
        }, BaseUrl);

        var result =  await _sut.GetFullUrlAsync("test-alias");

        result.Should().Be("https://example.com");
    }

    [Fact]
    public async Task GetFullUrlAsync_WithUnknownAlias_ReturnsNull()
    {
        var result = await _sut.GetFullUrlAsync("nonexistent");

        result.Should().BeNull();
    }

    // --- GetAllAsync ---

    [Fact]
    public async Task GetAllAsync_ReturnsPaginatedUrlsWithMetadata()
    {
        await _sut.ShortenAsync(new ShortenUrlRequest { FullUrl = "https://one.com", CustomAlias = "one" }, BaseUrl);
        await _sut.ShortenAsync(new ShortenUrlRequest { FullUrl = "https://two.com", CustomAlias = "two" }, BaseUrl);

        var result = await _sut.GetAllAsync(BaseUrl, page: 1, pageSize: 10);

        result.TotalCount.Should().Be(2);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(10);
        result.Items.Should().HaveCount(2);
        result.Items.Should().Contain(r => r.Alias == "one");
        result.Items.Should().Contain(r => r.Alias == "two");
    }

    [Fact]
    public async Task GetAllAsync_EachItemHasCorrectShortUrl()
    {
        await _sut.ShortenAsync(new ShortenUrlRequest { FullUrl = "https://example.com", CustomAlias = "abc" }, BaseUrl);

        var results = (await _sut.GetAllAsync(BaseUrl, page: 1, pageSize: 10)).Items.ToList();

        results.Single().ShortUrl.Should().Be($"{BaseUrl}/abc");
    }

    [Fact]
    public async Task GetAllAsync_WhenEmpty_ReturnsEmptyPageWithMetadata()
    {
        var result = await _sut.GetAllAsync(BaseUrl, page: 1, pageSize: 10);

        result.TotalCount.Should().Be(0);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(10);
        result.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAllAsync_ReturnsRequestedPageInNewestFirstOrder()
    {
        var createdAt = DateTime.UtcNow;
        _db.ShortenedUrls.AddRange(
            new ShortenedUrl { Alias = "first", FullUrl = "https://one.com", CreatedAt = createdAt },
            new ShortenedUrl { Alias = "second", FullUrl = "https://two.com", CreatedAt = createdAt },
            new ShortenedUrl { Alias = "third", FullUrl = "https://three.com", CreatedAt = createdAt },
            new ShortenedUrl { Alias = "fourth", FullUrl = "https://four.com", CreatedAt = createdAt },
            new ShortenedUrl { Alias = "fifth", FullUrl = "https://five.com", CreatedAt = createdAt });
        await _db.SaveChangesAsync();

        var result = await _sut.GetAllAsync(BaseUrl, page: 2, pageSize: 2);

        result.TotalCount.Should().Be(5);
        result.Page.Should().Be(2);
        result.PageSize.Should().Be(2);
        result.Items.Select(item => item.Alias).Should().Equal("third", "second");
    }

    [Fact]
    public async Task GetAllAsync_WhenPageIsOutOfRange_ReturnsEmptyPageWithMetadata()
    {
        await _sut.ShortenAsync(new ShortenUrlRequest { FullUrl = "https://one.com", CustomAlias = "one" }, BaseUrl);
        await _sut.ShortenAsync(new ShortenUrlRequest { FullUrl = "https://two.com", CustomAlias = "two" }, BaseUrl);

        var result = await _sut.GetAllAsync(BaseUrl, page: 3, pageSize: 1);

        result.TotalCount.Should().Be(2);
        result.Page.Should().Be(3);
        result.PageSize.Should().Be(1);
        result.Items.Should().BeEmpty();
    }

    // --- DeleteAsync ---

    [Fact]
    public async Task DeleteAsync_WithExistingAlias_ReturnsTrueAndRemovesEntry()
    {
        await _sut.ShortenAsync(new ShortenUrlRequest { FullUrl = "https://example.com", CustomAlias = "to-delete" }, BaseUrl);

        var deleted = await _sut.DeleteAsync("to-delete");
        var afterDelete = await _sut.GetFullUrlAsync("to-delete");

        deleted.Should().BeTrue();
        afterDelete.Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_WithUnknownAlias_ReturnsFalse()
    {
        var result = await _sut.DeleteAsync("ghost");

        result.Should().BeFalse();
    }
}
