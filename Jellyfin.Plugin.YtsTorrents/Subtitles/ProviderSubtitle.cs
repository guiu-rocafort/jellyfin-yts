namespace Jellyfin.Plugin.YtsTorrents.Subtitles;

/// <summary>A result from one of Jellyfin's configured subtitle providers.</summary>
public record ProviderSubtitle(
    string Id,
    string ProviderName,
    string LanguageCode,
    string Name,
    string Format,
    float? Rating,
    int? DownloadCount,
    bool? HearingImpaired,
    bool? Forced);
