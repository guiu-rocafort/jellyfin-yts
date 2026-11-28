using System.Collections.Generic;

namespace Jellyfin.Plugin.YtsTorrents.Api.Dto;

public record SubtitleDto(string Path, string Language, string LanguageCode, int Rating, string Release);

public record SubtitleSearchResultDto(
    long MovieId,
    string Title,
    int Year,
    string ImdbCode,
    IReadOnlyList<SubtitleDto> Subtitles);
