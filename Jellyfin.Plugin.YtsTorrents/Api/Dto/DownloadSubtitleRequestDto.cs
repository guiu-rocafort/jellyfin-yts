namespace Jellyfin.Plugin.YtsTorrents.Api.Dto;

public class DownloadSubtitleRequestDto
{
    public long MovieId { get; set; }

    public string Path { get; set; } = string.Empty;

    public string Language { get; set; } = string.Empty;
}
