using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.YtsTorrents.Subtitles;

/// <summary>
/// Pure HTML-parsing seam for YIFY Subtitles, kept separate from HTTP concerns so it can be unit
/// tested with canned pages. The site has no API; these parsers are tied to the markup used by
/// <c>/movie-imdb/{imdbId}</c>, <c>/subtitles/{slug}</c> and <c>/search?q={title}</c>.
/// </summary>
public static class YifySubtitlesParser
{
    private static readonly Regex MovieRowRegex = new(
        @"<tr\s+data-id=""\d+""[^>]*>(?<body>.*?)</tr>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex LanguageRegex = new(
        @"<span\s+class=""sub-lang"">(?<value>.*?)</span>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex RatingRegex = new(
        @"<td\s+class=""rating-cell"">.*?<span\s+class=""label[^""]*"">(?<value>[^<]*)</span>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex SubtitleLinkRegex = new(
        @"<a\s+href=""(?<path>/subtitles/[^""]+)""[^>]*>(?<text>.*?)</a>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex SearchResultRegex = new(
        @"<li\s+class=""media\s+media-movie-clickable"">(?<body>.*?)</li>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex ImdbLinkRegex = new(
        @"href=""/movie-imdb/(?<imdb>tt\d+)""",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex SearchTitleRegex = new(
        @"<h3\s+class=""media-heading""[^>]*>(?<value>.*?)</h3>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex SearchYearRegex = new(
        @"<span\s+class=""movinfo-section"">\s*(?<year>\d{4})<small>",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex DownloadLinkAfterClassRegex = new(
        @"<a[^>]*\bclass=""[^""]*\bdownload-subtitle\b[^""]*""[^>]*\bhref=""(?<href>[^""]+)""",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex DownloadLinkBeforeClassRegex = new(
        @"<a[^>]*\bhref=""(?<href>[^""]+)""[^>]*\bclass=""[^""]*\bdownload-subtitle\b[^""]*""",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex TagRegex = new(@"<[^>]+>", RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex WhitespaceRegex = new(@"\s+", RegexOptions.Compiled);

    private static readonly Regex LeadingSubtitleWordRegex = new(
        @"^\s*subtitle\s+",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// Parses the list of available subtitles from a YIFY Subtitles movie page. Exact duplicates
    /// (same language and release) are collapsed, keeping the highest-rated entry.
    /// </summary>
    public static IReadOnlyList<YifySubtitle> ParseMoviePage(string html)
    {
        var byKey = new Dictionary<string, YifySubtitle>(StringComparer.OrdinalIgnoreCase);

        foreach (Match row in MovieRowRegex.Matches(html))
        {
            var body = row.Groups["body"].Value;

            var language = ParseText(LanguageRegex.Match(body).Groups["value"].Value);
            var link = SubtitleLinkRegex.Match(body);
            if (string.IsNullOrWhiteSpace(language) || !link.Success)
            {
                continue;
            }

            var release = ParseText(link.Groups["text"].Value);
            release = LeadingSubtitleWordRegex.Replace(release, string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(release))
            {
                release = language;
            }

            var subtitle = new YifySubtitle(
                WebUtility.HtmlDecode(link.Groups["path"].Value),
                language,
                ParseRating(RatingRegex.Match(body).Groups["value"].Value),
                release);

            var key = $"{language}\u001f{release}";
            if (!byKey.TryGetValue(key, out var existing) || subtitle.Rating > existing.Rating)
            {
                byKey[key] = subtitle;
            }
        }

        return byKey.Values.ToList();
    }

    /// <summary>Extracts the ZIP archive path from a subtitle detail page, if present.</summary>
    public static string? ParseDownloadPage(string html)
    {
        var match = DownloadLinkAfterClassRegex.Match(html);
        if (!match.Success)
        {
            match = DownloadLinkBeforeClassRegex.Match(html);
        }

        if (!match.Success)
        {
            return null;
        }

        return WebUtility.HtmlDecode(match.Groups["href"].Value);
    }

    /// <summary>Parses movie results from the YIFY Subtitles search page.</summary>
    public static IReadOnlyList<YifyMovieSearchResult> ParseSearchResults(string html)
    {
        var results = new List<YifyMovieSearchResult>();

        foreach (Match row in SearchResultRegex.Matches(html))
        {
            var body = row.Groups["body"].Value;
            var imdb = ImdbLinkRegex.Match(body);
            var title = SearchTitleRegex.Match(body);
            if (!imdb.Success || !title.Success)
            {
                continue;
            }

            var yearMatch = SearchYearRegex.Match(body);
            results.Add(new YifyMovieSearchResult(
                imdb.Groups["imdb"].Value,
                ParseText(title.Groups["value"].Value),
                yearMatch.Success && int.TryParse(yearMatch.Groups["year"].Value, out var year) ? year : 0));
        }

        return results;
    }

    private static int ParseRating(string value)
    {
        return int.TryParse(value.Trim(), out var rating) ? rating : 0;
    }

    private static string ParseText(string value)
    {
        var withoutTags = TagRegex.Replace(value, " ");
        return WhitespaceRegex.Replace(WebUtility.HtmlDecode(withoutTags), " ").Trim();
    }
}
