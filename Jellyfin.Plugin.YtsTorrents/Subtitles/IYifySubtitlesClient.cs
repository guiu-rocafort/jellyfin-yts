using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.YtsTorrents.Subtitles;

public interface IYifySubtitlesClient
{
    Task<IReadOnlyList<YifySubtitle>> GetForMovieAsync(string imdbId, CancellationToken cancellationToken);

    Task<IReadOnlyList<YifyMovieSearchResult>> SearchMoviesAsync(string query, CancellationToken cancellationToken);

    Task<string> GetDownloadPathAsync(string subtitlePagePath, CancellationToken cancellationToken);

    Task<byte[]> DownloadArchiveAsync(string archivePath, CancellationToken cancellationToken);
}
