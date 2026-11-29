using System;
using System.Collections.Generic;

namespace Jellyfin.Plugin.YtsTorrents.Subtitles;

/// <summary>External subtitle formats the installer knows how to name and write.</summary>
public static class SubtitleFormats
{
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".srt", ".ass", ".ssa", ".vtt", ".sub", ".idx",
    };

    public static bool Supports(string extension) => SupportedExtensions.Contains(extension);

    public static string Normalize(string? format)
    {
        var trimmed = (format ?? string.Empty).Trim().TrimStart('.');
        return trimmed.Length == 0 ? "srt" : trimmed.ToLowerInvariant();
    }
}
