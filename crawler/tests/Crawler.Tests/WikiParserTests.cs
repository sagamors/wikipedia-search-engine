using WikiCrawler;

namespace Crawler.Tests;

public class WikiParserTests
{
    [Fact]
    public void GetLinks_returns_only_articles_from_content()
    {
        var html = @"
            <a href=""/wiki/Main_Page"">menu</a>
            <div id=""mw-content-text"">
                <a href=""/wiki/Apache_Lucene"">Lucene</a>
                <a href=""/wiki/Search_engine#History"">search</a>
                <a href=""/wiki/Search_engine"">search again</a>
                <a href=""https://en.wikipedia.org/wiki/Machine_learning"">ml</a>
                <a href=""https://de.wikipedia.org/wiki/Elasticsearch"">de</a>
                <a href=""/wiki/File:Logo.svg"">file</a>
                <a href=""https://en.wikipedia.org/wiki/Graylog?action=edit&redlink=1"">no such page</a>
                <a href=""#cite_note-1"">cite</a>
            </div>";

        var links = WikiParser.GetLinks(html);

        Assert.Equal(
        [
            "https://en.wikipedia.org/wiki/Apache_Lucene",
            "https://en.wikipedia.org/wiki/Search_engine",
            "https://en.wikipedia.org/wiki/Machine_learning",
        ], links);
    }

    [Fact]
    public void GetTitle_takes_first_heading()
    {
        var html = @"<title>Lucene - Wikipedia</title><h1 id=""firstHeading""><span>Apache Lucene</span></h1>";

        Assert.Equal("Apache Lucene", WikiParser.GetTitle(html));
    }

    [Fact]
    public void NormalizeUrl_removes_anchor()
    {
        Assert.Equal("https://en.wikipedia.org/wiki/Elasticsearch",
            WikiParser.NormalizeUrl("https://en.wikipedia.org/wiki/Elasticsearch#History"));
    }
}
