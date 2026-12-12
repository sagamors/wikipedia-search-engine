using AngleSharp.Html.Parser;

namespace WikiCrawler;

public static class WikiParser
{
    private const string BaseUrl = "https://en.wikipedia.org";
    private static readonly HtmlParser Parser = new();

    public static string NormalizeUrl(string url)
    {
        var uri = new Uri(url);
        if (uri.Host != "en.wikipedia.org" || !IsArticle(uri.AbsolutePath))
            throw new ArgumentException("not a wikipedia article: " + url);

        return BaseUrl + uri.AbsolutePath;
    }

    public static List<string> GetLinks(string html)
    {
        var doc = Parser.ParseDocument(html);

        // берем ссылки только из текста статьи, без меню и футера
        var content = doc.GetElementById("mw-content-text") ?? doc.DocumentElement;

        var links = new List<string>();
        foreach (var a in content.QuerySelectorAll("a[href]"))
        {
            // ссылки бывают и /wiki/Name, и полным адресом https://en.wikipedia.org/wiki/Name
            if (!Uri.TryCreate(new Uri(BaseUrl), a.GetAttribute("href"), out var uri) || uri.Host != "en.wikipedia.org")
                continue;

            // ссылки с параметрами - это редактирование и несуществующие статьи (?action=edit&redlink=1)
            if (uri.Query != "")
                continue;

            if (IsArticle(uri.AbsolutePath))
                links.Add(BaseUrl + uri.AbsolutePath);
        }

        return links.Distinct().ToList();
    }

    public static string GetTitle(string html)
    {
        var doc = Parser.ParseDocument(html);
        var h1 = doc.GetElementById("firstHeading");
        return h1 != null ? h1.TextContent.Trim() : doc.Title ?? "";
    }

    // статьи - это /wiki/Name, а служебные страницы вида /wiki/File:..., /wiki/Help:... пропускаем
    private static bool IsArticle(string path)
    {
        if (!path.StartsWith("/wiki/"))
            return false;

        var name = path.Substring("/wiki/".Length);
        return name != "" && name != "Main_Page" && !name.Contains(':');
    }
}
