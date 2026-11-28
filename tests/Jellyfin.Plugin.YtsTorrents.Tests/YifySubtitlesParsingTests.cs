using Jellyfin.Plugin.YtsTorrents.Subtitles;

namespace Jellyfin.Plugin.YtsTorrents.Tests;

public class YifySubtitlesParsingTests
{
    private const string MoviePage = """
    <table class="table other-subs">
      <tbody>
        <tr data-id="1">
          <td class="rating-cell"><span class="label label-success">4</span></td>
          <td class="flag-cell"><span class="flag flag-gb"></span><span class="sub-lang">English</span></td>
          <td><a href="/subtitles/example-english-yify-1"><span class="text-muted">subtitle</span> Movie.2020.1080p.BluRay.x264.YIFY</a></td>
          <td class="other-cell"></td>
          <td class="uploader-cell"><a href="/user/sub">sub</a></td>
        </tr>
        <tr data-id="2">
          <td class="rating-cell"><span class="label label-danger">1</span></td>
          <td class="flag-cell"><span class="flag flag-gb"></span><span class="sub-lang">English</span></td>
          <td><a href="/subtitles/example-english-yify-2"><span class="text-muted">subtitle</span> Movie.2020.1080p.BluRay.x264.YIFY</a></td>
          <td class="other-cell"></td>
          <td class="uploader-cell"><a href="/user/sub">sub</a></td>
        </tr>
        <tr data-id="3">
          <td class="rating-cell"><span class="label">2</span></td>
          <td class="flag-cell"><span class="flag flag-fr"></span><span class="sub-lang">French</span></td>
          <td><a href="/subtitles/example-french-yify-3"><span class="text-muted">subtitle</span> Movie.2020.720p.BluRay</a></td>
          <td class="other-cell"></td>
          <td class="uploader-cell"><a href="/user/sub">sub</a></td>
        </tr>
      </tbody>
    </table>
    """;

    private const string DetailPage = """
    <a class="btn-icon download-subtitle" href="/subtitle/example-english-yify-1.zip"><span class="title">DOWNLOAD SUBTITLE</span></a>
    """;

    private const string DetailPageHrefFirst = """
    <a href="/subtitle/example-english-yify-1.zip" class="btn-icon download-subtitle"><span class="title">DOWNLOAD SUBTITLE</span></a>
    """;

    private const string SearchPage = """
    <ul class="media-list">
      <li class="media media-movie-clickable">
        <div class="media-left media-middle"><a href="/movie-imdb/tt1234567"><img></a></div>
        <div class="media-body">
          <a href="/movie-imdb/tt1234567">
            <div class="col-xs-12"><h3 class="media-heading" itemprop="name">Example Movie</h3></div>
            <div class="col-sm-6 col-xs-12 movie-genre">
              <span class="movinfo-section">2020<small>year</small></span>
            </div>
          </a>
        </div>
      </li>
    </ul>
    """;

    [Fact]
    public void ParseMoviePage_MapsAndDeduplicatesSubtitles()
    {
        var subtitles = YifySubtitlesParser.ParseMoviePage(MoviePage);

        Assert.Equal(2, subtitles.Count);

        var english = Assert.Single(subtitles, s => s.Language == "English");
        Assert.Equal("/subtitles/example-english-yify-1", english.PagePath);
        Assert.Equal(4, english.Rating);
        Assert.Equal("Movie.2020.1080p.BluRay.x264.YIFY", english.Release);

        var french = Assert.Single(subtitles, s => s.Language == "French");
        Assert.Equal(2, french.Rating);
    }

    [Theory]
    [InlineData(DetailPage)]
    [InlineData(DetailPageHrefFirst)]
    public void ParseDownloadPage_FindsArchivePathRegardlessOfAttributeOrder(string html)
    {
        Assert.Equal("/subtitle/example-english-yify-1.zip", YifySubtitlesParser.ParseDownloadPage(html));
    }

    [Fact]
    public void ParseDownloadPage_WithoutDownloadLink_ReturnsNull()
    {
        Assert.Null(YifySubtitlesParser.ParseDownloadPage("<html><body>login</body></html>"));
    }

    [Fact]
    public void ParseSearchResults_ExtractsImdbIdTitleAndYear()
    {
        var result = Assert.Single(YifySubtitlesParser.ParseSearchResults(SearchPage));

        Assert.Equal("tt1234567", result.ImdbId);
        Assert.Equal("Example Movie", result.Title);
        Assert.Equal(2020, result.Year);
    }

    [Fact]
    public void ParseMoviePage_OnEmptyBody_ReturnsNothing()
    {
        Assert.Empty(YifySubtitlesParser.ParseMoviePage("<html><body>Cloudflare</body></html>"));
    }
}
