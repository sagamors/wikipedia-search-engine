using WikiCrawler;

namespace Crawler.Tests;

// фейковая википедия: статья -> на какие статьи ссылается
class FakeFetcher : IFetcher
{
    private readonly Dictionary<string, string[]> _links;
    public List<string> Requested = new();

    public FakeFetcher(Dictionary<string, string[]> links)
    {
        _links = links;
    }

    public Task<Page> Fetch(string url)
    {
        Requested.Add(url);
        var name = url.Replace("https://en.wikipedia.org/wiki/", "");
        var html = "<div id=\"mw-content-text\">";
        foreach (var link in _links[name])
            html += $"<a href=\"/wiki/{link}\">{link}</a>";
        html += "</div>";
        return Task.FromResult(new Page(url, name, html, 200));
    }
}

class MemoryStore : IPageStore
{
    public Dictionary<string, Page> Pages = new();
    public List<string> Saved = new();

    public Task<Page?> Get(string url) =>
        Task.FromResult(Pages.TryGetValue(url, out var page) ? page : null);

    public Task Save(Page page)
    {
        Pages.Add(page.Url, page); // упадет, если сохраним дубль
        Saved.Add(page.Title);
        return Task.CompletedTask;
    }
}

public class CrawlerTests
{
    private const string Seed = "https://en.wikipedia.org/wiki/A";

    // A -> B, C;  B -> A, D;  C -> D, E;  D -> F
    private readonly Dictionary<string, string[]> _wiki = new()
    {
        ["A"] = ["B", "C"],
        ["B"] = ["A", "D"],
        ["C"] = ["D", "E"],
        ["D"] = ["F"],
        ["E"] = [],
        ["F"] = [],
    };

    [Fact]
    public async Task Bfs_respects_max_depth_and_does_not_loop()
    {
        var store = new MemoryStore();
        await new BfsCrawler(new FakeFetcher(_wiki), store, maxDepth: 2, maxPages: 100).Crawl(Seed);

        // F на глубине 3, его быть не должно
        Assert.Equal(["A", "B", "C", "D", "E"], store.Saved);
    }

    [Fact]
    public async Task Stops_at_max_pages()
    {
        var store = new MemoryStore();
        await new BfsCrawler(new FakeFetcher(_wiki), store, maxDepth: 5, maxPages: 3).Crawl(Seed);

        Assert.Equal(3, store.Pages.Count);
    }

    [Fact]
    public async Task Second_run_does_not_download_again()
    {
        var store = new MemoryStore();
        await new BfsCrawler(new FakeFetcher(_wiki), store, maxDepth: 2, maxPages: 100).Crawl(Seed);

        var fetcher = new FakeFetcher(_wiki);
        await new BfsCrawler(fetcher, store, maxDepth: 2, maxPages: 100).Crawl(Seed);

        Assert.Empty(fetcher.Requested);
    }
}
