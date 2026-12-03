using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PickleballTournaments.Api.Domain;
using PickleballTournaments.Api.Scraping;
using PickleballTournaments.Api.Scraping.PickleballBrackets;
using Xunit;

namespace PickleballTournaments.Tests;

public class PickleballBracketsScraperTests
{
    private const string OldActionId = "1111111111111111111111111111111111111111";
    private const string NewActionId = "2222222222222222222222222222222222222222";

    private static readonly MetroCity Houston = new()
    {
        Name = "Houston", State = "TX", Latitude = 29.7604, Longitude = -95.3698, Zip = "77002",
    };

    private static readonly ScrapingOptions Options = new() { RadiusMiles = 100, MinDelayMs = 0, MaxDelayMs = 0 };

    [Fact]
    public async Task ScrapeAsync_StaleActionIdReturns404_RediscoversAndSucceeds()
    {
        // The site's chunk first advertises the old ID, so discovery caches it.
        var handler = new FakeSiteHandler { AdvertisedActionId = OldActionId, AcceptedActionId = OldActionId };
        var factory = new FakeHttpClientFactory(handler);
        var discovery = new ServerActionDiscovery(factory, NullLogger<ServerActionDiscovery>.Instance);
        Assert.Equal(OldActionId, await discovery.GetActionIdAsync(CancellationToken.None));

        // Then the site redeploys: the old ID now 404s and the chunk advertises a new one.
        handler.AdvertisedActionId = NewActionId;
        handler.AcceptedActionId = NewActionId;

        var scraper = new PickleballBracketsScraper(
            factory, discovery, Microsoft.Extensions.Options.Options.Create(Options),
            NullLogger<PickleballBracketsScraper>.Instance);

        var results = await scraper.ScrapeAsync(
            Houston, new DateOnly(2026, 7, 1), new DateOnly(2026, 10, 1), CancellationToken.None);

        Assert.NotEmpty(results);
        Assert.Contains(results, r => r.Name == "Liveball x Courtside Moneyball");
        Assert.Contains(handler.PostedActionIds, id => id == OldActionId);
        Assert.Equal(NewActionId, handler.PostedActionIds[^1]);
    }

    [Fact]
    public async Task ScrapeAsync_StillFailingAfterRediscovery_ThrowsWithStatus()
    {
        var handler = new FakeSiteHandler { AdvertisedActionId = OldActionId, AcceptedActionId = "none" };
        var factory = new FakeHttpClientFactory(handler);
        var discovery = new ServerActionDiscovery(factory, NullLogger<ServerActionDiscovery>.Instance);
        var scraper = new PickleballBracketsScraper(
            factory, discovery, Microsoft.Extensions.Options.Options.Create(Options),
            NullLogger<PickleballBracketsScraper>.Instance);

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => scraper.ScrapeAsync(
            Houston, new DateOnly(2026, 7, 1), new DateOnly(2026, 10, 1), CancellationToken.None));

        Assert.Equal(HttpStatusCode.NotFound, ex.StatusCode);
        Assert.Equal(2, handler.PostedActionIds.Count);
    }

    private sealed class FakeHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) =>
            new(handler, disposeHandler: false) { BaseAddress = new Uri("https://pickleballtournaments.com/") };
    }

    /// <summary>Stands in for pickleballtournaments.com: the search page, one script chunk, and the server action.</summary>
    private sealed class FakeSiteHandler : HttpMessageHandler
    {
        private const string ChunkPath = "/_next/static/chunks/app/search/page-abc123.js";

        public required string AdvertisedActionId { get; set; }
        public required string AcceptedActionId { get; set; }
        public List<string> PostedActionIds { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;

            if (request.Method == HttpMethod.Get && path == "/search")
                return Text($"<html><script src=\"{ChunkPath}\"></script></html>", "text/html");

            if (request.Method == HttpMethod.Get && path == ChunkPath)
                return Text(
                    $"(0,a.createServerReference)(\"{AdvertisedActionId}\",a.callServer,void 0,a.findSourceMapURL,\"getTournaments\")",
                    "application/javascript");

            if (request.Method == HttpMethod.Post && path == "/search")
            {
                var id = request.Headers.GetValues("Next-Action").Single();
                PostedActionIds.Add(id);
                if (id != AcceptedActionId)
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));

                var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "brackets-flight-page1.txt"));
                return Text(fixture, "text/x-component");
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        private static Task<HttpResponseMessage> Text(string body, string mediaType) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, mediaType),
            });
    }
}
