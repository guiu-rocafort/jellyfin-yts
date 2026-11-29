using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.YtsTorrents.Yts;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Controller.Subtitles;
using MediaBrowser.Model.Entities;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.YtsTorrents.Subtitles;

/// <summary>
/// Searches and downloads subtitles through Jellyfin's configured subtitle providers
/// (<see cref="ISubtitleManager"/>). This avoids scraping third-party sites directly: providers such
/// as OpenSubtitles are configured once in Jellyfin and handle their own authentication/API access.
/// </summary>
public class SubtitleService
{
    private readonly ISubtitleManager _subtitleManager;
    private readonly IEnumerable<ISubtitleProvider> _providers;
    private readonly ILibraryManager _libraryManager;
    private readonly ILogger<SubtitleService> _logger;

    public SubtitleService(
        ISubtitleManager subtitleManager,
        IEnumerable<ISubtitleProvider> providers,
        ILibraryManager libraryManager,
        ILogger<SubtitleService> logger)
    {
        _subtitleManager = subtitleManager;
        _providers = providers;
        _libraryManager = libraryManager;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ProviderSubtitle>> SearchAsync(
        YtsMovie movie,
        string? language,
        CancellationToken cancellationToken)
    {
        if (!_providers.Any(p => p.SupportedMediaTypes.Contains(VideoContentType.Movie)))
        {
            throw new InvalidOperationException(
                "No Jellyfin subtitle provider is configured for movies. Install and configure a subtitle provider (for example the OpenSubtitles plugin) in Dashboard -> Plugins, then try again.");
        }

        var languageCode = NormalizeLanguage(language);
        var request = new SubtitleSearchRequest
        {
            ContentType = VideoContentType.Movie,
            Name = movie.Title,
            ProductionYear = movie.Year,
            Language = languageCode,
            SearchAllProviders = true,
            IsAutomated = false,
        };

        if (IsImdbId(movie.ImdbCode))
        {
            request.ProviderIds[MetadataProvider.Imdb.ToString()] = movie.ImdbCode;
        }

        var results = await _subtitleManager.SearchSubtitles(request, cancellationToken).ConfigureAwait(false);

        return results
            .Where(r => !string.IsNullOrWhiteSpace(r.Id))
            .Select(r => new ProviderSubtitle(
                r.Id,
                string.IsNullOrWhiteSpace(r.ProviderName) ? "Unknown" : r.ProviderName,
                string.IsNullOrWhiteSpace(r.ThreeLetterISOLanguageName)
                    ? languageCode
                    : SubtitleLanguage.GetIsoCode(r.ThreeLetterISOLanguageName),
                string.IsNullOrWhiteSpace(r.Name) ? r.Comment ?? string.Empty : r.Name,
                SubtitleFormats.Normalize(r.Format),
                r.CommunityRating,
                r.DownloadCount,
                r.HearingImpaired,
                r.Forced))
            .OrderByDescending(r => r.Rating ?? 0)
            .ThenByDescending(r => r.DownloadCount ?? 0)
            .ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public async Task<string> InstallAsync(
        YtsMovie movie,
        string subtitleId,
        string? language,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(subtitleId))
        {
            throw new ArgumentException("A subtitle id is required.", nameof(subtitleId));
        }

        var response = await _subtitleManager.GetRemoteSubtitles(subtitleId, cancellationToken).ConfigureAwait(false);
        using var stream = response.Stream;
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);

        if (buffer.Length == 0)
        {
            throw new InvalidOperationException("The subtitle provider returned an empty subtitle file.");
        }

        var extension = "." + SubtitleFormats.Normalize(response.Format);
        if (!SubtitleFormats.Supports(extension))
        {
            throw new InvalidOperationException($"The subtitle provider returned an unsupported format ({extension}).");
        }

        var configuration = Plugin.Instance?.Configuration
            ?? throw new InvalidOperationException("Plugin configuration is unavailable.");

        var languageForName = string.IsNullOrWhiteSpace(response.Language) ? language : response.Language;
        var targetPath = SubtitleInstaller.Install(
            configuration.LibraryFolderPath,
            movie.Title,
            movie.Year,
            languageForName,
            extension,
            buffer.ToArray());

        _libraryManager.QueueLibraryScan();
        _logger.LogInformation(
            "Installed subtitle for '{Title}' ({Year}) at '{Path}'",
            movie.Title,
            movie.Year,
            targetPath);

        return targetPath;
    }

    private static string NormalizeLanguage(string? language) =>
        string.IsNullOrWhiteSpace(language) ? "en" : language.Trim();

    private static bool IsImdbId(string? value) =>
        !string.IsNullOrEmpty(value)
        && value.StartsWith("tt", StringComparison.OrdinalIgnoreCase)
        && value.Length > 2
        && value.Skip(2).All(char.IsAsciiDigit);
}
