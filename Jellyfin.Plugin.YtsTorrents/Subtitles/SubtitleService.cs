using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.YtsTorrents.Yts;
using MediaBrowser.Controller.Library;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.YtsTorrents.Subtitles;

/// <summary>
/// Resolves a YTS movie to its YIFY Subtitles page, and installs a chosen subtitle next to the
/// movie in the library. Movies are looked up by IMDb id when YTS provides one, falling back to a
/// title/year search at both YTS and YIFY Subtitles when it does not.
/// </summary>
public class SubtitleService
{
    private readonly IYtsClient _ytsClient;
    private readonly IYifySubtitlesClient _yifyClient;
    private readonly ILibraryManager _libraryManager;
    private readonly ILogger<SubtitleService> _logger;

    public SubtitleService(
        IYtsClient ytsClient,
        IYifySubtitlesClient yifyClient,
        ILibraryManager libraryManager,
        ILogger<SubtitleService> logger)
    {
        _ytsClient = ytsClient;
        _yifyClient = yifyClient;
        _libraryManager = libraryManager;
        _logger = logger;
    }

    public async Task<IReadOnlyList<YifySubtitle>> SearchAsync(YtsMovie movie, CancellationToken cancellationToken)
    {
        var imdbId = await ResolveImdbIdAsync(movie, cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrEmpty(imdbId))
        {
            var byImdb = await _yifyClient.GetForMovieAsync(imdbId, cancellationToken).ConfigureAwait(false);
            if (byImdb.Count > 0)
            {
                return byImdb;
            }
        }

        // No IMDb match (or no subtitles under that id): fall back to YIFY's own title search.
        var results = await _yifyClient.SearchMoviesAsync(movie.Title, cancellationToken).ConfigureAwait(false);
        var match = results.FirstOrDefault(r => r.Year == movie.Year) ?? results.FirstOrDefault();
        if (match is null)
        {
            return Array.Empty<YifySubtitle>();
        }

        return await _yifyClient.GetForMovieAsync(match.ImdbId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<string> InstallAsync(
        YtsMovie movie,
        string subtitlePagePath,
        string? language,
        CancellationToken cancellationToken)
    {
        var downloadPath = await _yifyClient.GetDownloadPathAsync(subtitlePagePath, cancellationToken).ConfigureAwait(false);
        var archive = await _yifyClient.DownloadArchiveAsync(downloadPath, cancellationToken).ConfigureAwait(false);
        var file = SubtitleArchive.Extract(archive);

        var configuration = Plugin.Instance?.Configuration
            ?? throw new InvalidOperationException("Plugin configuration is unavailable.");

        var targetPath = SubtitleInstaller.Install(
            configuration.LibraryFolderPath,
            movie.Title,
            movie.Year,
            language,
            file.Extension,
            file.Content);

        _libraryManager.QueueLibraryScan();
        _logger.LogInformation(
            "Installed {Language} subtitle for '{Title}' ({Year}) at '{Path}'",
            language,
            movie.Title,
            movie.Year,
            targetPath);

        return targetPath;
    }

    private async Task<string?> ResolveImdbIdAsync(YtsMovie movie, CancellationToken cancellationToken)
    {
        if (IsImdbId(movie.ImdbCode))
        {
            return movie.ImdbCode;
        }

        try
        {
            var candidates = await _ytsClient.SearchAsync(movie.Title, 10, cancellationToken).ConfigureAwait(false);
            var match = candidates.FirstOrDefault(m => m.Year == movie.Year && IsImdbId(m.ImdbCode))
                ?? candidates.FirstOrDefault(m => IsImdbId(m.ImdbCode));
            return match?.ImdbCode;
        }
        catch (YtsUnavailableException ex)
        {
            _logger.LogDebug(ex, "YTS lookup for an IMDb id failed for '{Title}' ({Year})", movie.Title, movie.Year);
            return null;
        }
    }

    private static bool IsImdbId(string? value) =>
        !string.IsNullOrEmpty(value)
        && value.StartsWith("tt", StringComparison.OrdinalIgnoreCase)
        && value.Length > 2
        && value.Skip(2).All(char.IsAsciiDigit);
}
