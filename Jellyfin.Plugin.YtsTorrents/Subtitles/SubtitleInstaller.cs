using System;
using System.IO;
using System.Linq;
using Jellyfin.Plugin.YtsTorrents.Downloads;

namespace Jellyfin.Plugin.YtsTorrents.Subtitles;

/// <summary>
/// Writes a downloaded subtitle next to the movie it belongs to, using Jellyfin's external
/// subtitle naming convention (<c>Movie (Year).en.srt</c>), so the library scanner picks it up
/// automatically. Writes are atomic like <see cref="FileImporter"/>: a ".partial" file first, then
/// a same-directory rename.
/// </summary>
public static class SubtitleInstaller
{
    private static readonly string[] VideoExtensions =
    {
        ".mkv", ".mp4", ".avi", ".mov", ".wmv", ".m4v", ".ts",
    };

    public static string Install(
        string libraryRoot,
        string movieTitle,
        int year,
        string? language,
        string extension,
        byte[] content)
    {
        if (string.IsNullOrWhiteSpace(libraryRoot))
        {
            throw new InvalidOperationException("Set the destination library folder in the plugin settings before downloading subtitles.");
        }

        if (!SubtitleFormats.Supports(extension))
        {
            throw new InvalidOperationException("The downloaded subtitle format is not supported.");
        }

        var targetDirectory = MovieFolderNamer.BuildTargetDir(libraryRoot, movieTitle, year);
        Directory.CreateDirectory(targetDirectory);

        var baseName = FindVideoBaseName(targetDirectory)
            ?? $"{MovieFolderNamer.SanitizeTitle(movieTitle)} ({year})";
        var languageCode = SubtitleLanguage.GetIsoCode(language);
        var targetPath = Path.Combine(targetDirectory, $"{baseName}.{languageCode}{extension.ToLowerInvariant()}");

        var partialPath = targetPath + FileImporter.PartialSuffix;
        File.Delete(partialPath);
        File.WriteAllBytes(partialPath, content);
        File.Move(partialPath, targetPath, true);

        return targetPath;
    }

    /// <summary>
    /// Subtitles installed before a movie was downloaded are named after the movie folder
    /// (<c>Title (Year).en.srt</c>) because the release filename was not known yet. Once the video
    /// is imported, rename those files to match the video's base name so Jellyfin associates them.
    /// </summary>
    public static int RenameForImportedVideo(string directory, string movieTitle, int year)
    {
        var videoBaseName = FindVideoBaseName(directory);
        if (videoBaseName is null)
        {
            return 0;
        }

        var prefix = $"{MovieFolderNamer.SanitizeTitle(movieTitle)} ({year}).";
        var renamed = 0;

        foreach (var path in Directory.EnumerateFiles(directory))
        {
            var name = Path.GetFileName(path);
            if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                || !SubtitleFormats.Supports(Path.GetExtension(name)))
            {
                continue;
            }

            var suffix = name.Substring(prefix.Length);
            var target = Path.Combine(directory, $"{videoBaseName}.{suffix}");
            if (string.Equals(path, target, StringComparison.Ordinal))
            {
                continue;
            }

            File.Move(path, target, true);
            renamed++;
        }

        return renamed;
    }

    private static string? FindVideoBaseName(string directory)
    {
        // The largest video is the feature; the others are usually samples or extras.
        return Directory.EnumerateFiles(directory)
            .Where(path => VideoExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
            .Select(path => new FileInfo(path))
            .OrderByDescending(file => file.Length)
            .ThenBy(file => file.Name, StringComparer.OrdinalIgnoreCase)
            .Select(file => Path.GetFileNameWithoutExtension(file.Name))
            .FirstOrDefault();
    }
}
