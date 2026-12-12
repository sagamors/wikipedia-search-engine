using WikiCrawler;

var connectionString = Env("POSTGRES_CONNECTION", "Host=localhost;Port=5432;Database=wiki;Username=wiki;Password=wiki");
var seed = Env("CRAWLER_SEED_URL", "https://en.wikipedia.org/wiki/Elasticsearch");
var maxDepth = int.Parse(Env("CRAWLER_MAX_DEPTH", "2"));
var maxPages = int.Parse(Env("CRAWLER_MAX_PAGES", "100"));
var delayMs = int.Parse(Env("CRAWLER_DELAY_MS", "200"));

var store = new PostgresPageStore(connectionString);
await store.CreateTable();

var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
// википедия требует User-Agent
http.DefaultRequestHeaders.UserAgent.ParseAdd("wiki-crawler/1.0 (study project)");

var crawler = new BfsCrawler(new HttpFetcher(http), store, maxDepth, maxPages, delayMs);

Console.WriteLine($"start {seed}, maxDepth={maxDepth}, maxPages={maxPages}");
await crawler.Crawl(seed);

static string Env(string name, string defaultValue) =>
    Environment.GetEnvironmentVariable(name) ?? defaultValue;
