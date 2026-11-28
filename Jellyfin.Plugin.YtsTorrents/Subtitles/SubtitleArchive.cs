using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace Jellyfin.Plugin.YtsTorrents.Subtitles;

/// <summary>Extracts the best subtitle file from a YIFY Subtitles ZIP archive.</summary>
public static class SubtitleArchive
{
    private const long MaxSubtitleBytes = 10 * 1024 * 1024;

    private static readonly HashSet<string> SubtitleExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".srt", ".ass", ".ssa", ".vtt", ".sub", ".idx",
    };

    public static bool Supports(string extension) => SubtitleExtensions.Contains(extension);

    public static YifySubtitleFile Extract(byte[] archiveBytes)
    {
        using var stream = new MemoryStream(archiveBytes);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);

        var entry = archive.Entries
            .Where(e => !string.IsNullOrEmpty(e.Name) && SubtitleExtensions.Contains(Path.GetExtension(e.Name)))
            .OrderBy(e => FormatRank(Path.GetExtension(e.Name)))
            .ThenByDescending(e => e.Length)
            .FirstOrDefault()
            ?? throw new InvalidOperationException("The subtitle archive did not contain a usable subtitle file.");

        if (entry.Length > MaxSubtitleBytes)
        {
            throw new InvalidOperationException("The subtitle file in the archive is unexpectedly large.");
        }

        using var entryStream = entry.Open();
        using var output = new MemoryStream();
        entryStream.CopyTo(output);

        return new YifySubtitleFile(Path.GetExtension(entry.Name).ToLowerInvariant(), output.ToArray());
    }

    private static int FormatRank(string extension) => extension.ToLowerInvariant() switch
    {
        ".srt" => 0,
        ".ass" => 1,
        ".ssa" => 2,
        ".vtt" => 3,
        ".sub" => 4,
        _ => 5,
    };
}
