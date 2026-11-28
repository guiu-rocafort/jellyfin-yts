using System.Collections.Generic;

namespace Jellyfin.Plugin.YtsTorrents.Subtitles;

/// <summary>A single subtitle listed on a YIFY Subtitles movie page.</summary>
/// <param name="PagePath">Same-site relative path to the subtitle's detail page (e.g. <c>/subtitles/...</c>).</param>
/// <param name="Language">Human-readable language name as shown by YIFY Subtitles.</param>
/// <param name="Rating">Community rating (YIFY uses 0-5); 0 when not present.</param>
/// <param name="Release">Release/version string the subtitle was made for.</param>
public record YifySubtitle(
    string PagePath,
    string Language,
    int Rating,
    string Release);

/// <summary>A movie returned by the YIFY Subtitles search page.</summary>
public record YifyMovieSearchResult(
    string ImdbId,
    string Title,
    int Year);

/// <summary>A subtitle file extracted from a downloaded YIFY Subtitles ZIP archive.</summary>
public record YifySubtitleFile(
    string Extension,
    byte[] Content);
