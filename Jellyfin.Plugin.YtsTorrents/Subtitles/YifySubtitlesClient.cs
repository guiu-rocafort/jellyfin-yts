using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.YtsTorrents.Subtitles;

public class YifySubtitlesClient : IYifySubtitlesClient
{
    private const string SubtitlePagePrefix = "/subtitles/";
    private const string ArchivePathPrefix = "/subtitle/";

    private readonly HttpClient _httpClient;

    public YifySubtitlesClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    private static string BaseUrl =>
        (Plugin.Instance?.Configuration.YifySubtitlesBaseUrl ?? "https://yifysubtitles.ch").TrimEnd('/');

    public async Task<IReadOnlyList<YifySubtitle>> GetForMovieAsync(string imdbId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(imdbId) || !imdbId.StartsWith("tt", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Not a valid IMDb identifier.", nameof(imdbId));
        }

        var html = await GetStringAsync($"{BaseUrl}/movie-imdb/{Uri.EscapeDataString(imdbId)}", cancellationToken).ConfigureAwait(false);
        return YifySubtitlesParser.ParseMoviePage(html);
    }

    public async Task<IReadOnlyList<YifyMovieSearchResult>> SearchMoviesAsync(string query, CancellationToken cancellationToken)
    {
        var url = $"{BaseUrl}/search?q={Uri.EscapeDataString(query ?? string.Empty)}";
        var html = await GetStringAsync(url, cancellationToken).ConfigureAwait(false);
        return YifySubtitlesParser.ParseSearchResults(html);
    }

    public async Task<string> GetDownloadPathAsync(string subtitlePagePath, CancellationToken cancellationToken)
    {
        var url = BuildUrl(subtitlePagePath, SubtitlePagePrefix);
        var html = await GetStringAsync(url, cancellationToken).ConfigureAwait(false);
        return YifySubtitlesParser.ParseDownloadPage(html)
            ?? throw new YifyUnavailableException("YIFY Subtitles did not expose a download link for that subtitle.");
    }

    public async Task<byte[]> DownloadArchiveAsync(string archivePath, CancellationToken cancellationToken)
    {
        var url = BuildUrl(archivePath, ArchivePathPrefix);
        HttpResponseMessage response;
        try
        {
            response = await _httpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException ex)
        {
            throw new YifyUnavailableException("Could not reach YIFY Subtitles: " + ex.Message, ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new YifyUnavailableException("YIFY Subtitles request timed out.", ex);
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new YifyUnavailableException($"YIFY Subtitles returned HTTP {(int)response.StatusCode} for the subtitle archive.");
        }

        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        if (bytes.Length < 4 || bytes[0] != 'P' || bytes[1] != 'K')
        {
            throw new YifyUnavailableException("YIFY Subtitles did not return a subtitle archive (likely a Cloudflare challenge page).");
        }

        return bytes;
    }

    private async Task<string> GetStringAsync(string url, CancellationToken cancellationToken)
    {
        HttpResponseMessage response;
        try
        {
            response = await _httpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException ex)
        {
            throw new YifyUnavailableException("Could not reach YIFY Subtitles: " + ex.Message, ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new YifyUnavailableException("YIFY Subtitles request timed out.", ex);
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new YifyUnavailableException($"YIFY Subtitles returned HTTP {(int)response.StatusCode}.");
        }

        if (body.Contains("cf-browser-verification", StringComparison.OrdinalIgnoreCase)
            || body.Contains("Just a moment...", StringComparison.OrdinalIgnoreCase))
        {
            throw new YifyUnavailableException("YIFY Subtitles returned a Cloudflare challenge page.");
        }

        return body;
    }

    private static string BuildUrl(string path, string requiredPrefix)
    {
        if (string.IsNullOrWhiteSpace(path)
            || !path.StartsWith(requiredPrefix, StringComparison.Ordinal)
            || path.StartsWith("//", StringComparison.Ordinal)
            || path.Contains("://", StringComparison.Ordinal)
            || path.Contains("..", StringComparison.Ordinal))
        {
            throw new ArgumentException("Not a valid YIFY Subtitles path.", nameof(path));
        }

        return BaseUrl + path;
    }
}
