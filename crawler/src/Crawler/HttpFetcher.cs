using System.Net;

namespace WikiCrawler;

public class HttpFetcher : IFetcher
{
    private readonly HttpClient _http;

    public HttpFetcher(HttpClient http)
    {
        _http = http;
    }

    public async Task<Page> Fetch(string url)
    {
        // если часто дергать, википедия отвечает 429 - ждем и пробуем еще раз
        for (var i = 1; i <= 3; i++)
        {
            var response = await _http.GetAsync(url);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                await Task.Delay(2000 * i);
                continue;
            }

            var html = await response.Content.ReadAsStringAsync();
            return new Page(url, WikiParser.GetTitle(html), html, (int)response.StatusCode);
        }

        throw new Exception("too many requests");
    }
}
