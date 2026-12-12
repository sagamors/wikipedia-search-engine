namespace WikiCrawler;

public interface ICrawler
{
    Task Crawl(string seed);
}

public record Page(string Url, string Title, string Html, int Status);

public interface IFetcher
{
    Task<Page> Fetch(string url);
}

public interface IPageStore
{
    Task<Page?> Get(string url);
    Task Save(Page page);
}

public class BfsCrawler : ICrawler
{
    private readonly IFetcher _fetcher;
    private readonly IPageStore _store;
    private readonly int _maxDepth;
    private readonly int _maxPages;
    private readonly int _delayMs;

    public BfsCrawler(IFetcher fetcher, IPageStore store, int maxDepth, int maxPages, int delayMs = 0)
    {
        _fetcher = fetcher;
        _store = store;
        _maxDepth = maxDepth;
        _maxPages = maxPages;
        _delayMs = delayMs;
    }

    public async Task Crawl(string seed)
    {
        var start = WikiParser.NormalizeUrl(seed);
        var queue = new Queue<(string Url, int Depth)>();
        var seen = new HashSet<string> { start };
        queue.Enqueue((start, 0));
        var count = 0;

        while (queue.Count > 0 && count < _maxPages)
        {
            var (url, depth) = queue.Dequeue();

            // если страница уже есть в базе, заново не качаем
            var page = await _store.Get(url);
            if (page == null)
            {
                try
                {
                    page = await _fetcher.Fetch(url);
                }
                catch (Exception e)
                {
                    Console.WriteLine($"error {url}: {e.Message}");
                    continue;
                }

                await _store.Save(page);
                Console.WriteLine($"saved {url} (depth {depth})");
                await Task.Delay(_delayMs);
            }

            count++;

            if (depth >= _maxDepth || page.Status != 200)
                continue;

            foreach (var link in WikiParser.GetLinks(page.Html))
            {
                if (seen.Add(link))
                    queue.Enqueue((link, depth + 1));
            }
        }

        Console.WriteLine($"done, pages: {count}");
    }
}
