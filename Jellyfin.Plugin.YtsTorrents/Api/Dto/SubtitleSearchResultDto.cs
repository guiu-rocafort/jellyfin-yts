using System.Collections.Generic;

namespace Jellyfin.Plugin.YtsTorrents.Api.Dto;

public record SubtitleDto(
    string Id,
    string ProviderName,
    string LanguageCode,
    string Name,
    string Format,
    float? Rating,
    int? DownloadCount,
    bool? HearingImpaired,
    bool? Forced);

public record SubtitleSearchResultDto(
    long MovieId,
    string Title,
    int Year,
    string ImdbCode,
    string Language,
    IReadOnlyList<SubtitleDto> Subtitles);
