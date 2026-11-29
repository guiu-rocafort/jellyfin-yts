using System;
using System.IO;
using System.Text;
using Jellyfin.Plugin.YtsTorrents.Subtitles;

namespace Jellyfin.Plugin.YtsTorrents.Tests;

public class SubtitleInstallerTests
{
    [Theory]
    [InlineData(".srt", true)]
    [InlineData(".ass", true)]
    [InlineData(".vtt", true)]
    [InlineData(".txt", false)]
    public void SubtitleFormats_SupportsKnownExtensions(string extension, bool expected)
    {
        Assert.Equal(expected, SubtitleFormats.Supports(extension));
    }

    [Fact]
    public void Install_WritesSubtitleNamedAfterExistingVideo()
    {
        var library = Path.Combine(Path.GetTempPath(), "yts-subtest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(library, "Example Movie (2020)"));

        try
        {
            var movieDir = Path.Combine(library, "Example Movie (2020)");
            File.WriteAllText(Path.Combine(movieDir, "Example.Movie.2020.1080p.mkv"), string.Empty);

            var target = SubtitleInstaller.Install(
                library,
                "Example Movie",
                2020,
                "English",
                ".srt",
                Encoding.UTF8.GetBytes("1\n00:00:00,000 --> 00:00:01,000\nHello\n"));

            Assert.Equal(Path.Combine(movieDir, "Example.Movie.2020.1080p.en.srt"), target);
            Assert.True(File.Exists(target));
            Assert.Empty(Directory.GetFiles(movieDir, "*.partial"));
        }
        finally
        {
            Directory.Delete(library, recursive: true);
        }
    }

    [Fact]
    public void RenameForImportedVideo_RetargetsPreInstalledSubtitleToVideoBaseName()
    {
        var movieDir = Path.Combine(Path.GetTempPath(), "yts-subtest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(movieDir);

        try
        {
            File.WriteAllText(Path.Combine(movieDir, "Example.Movie.2020.1080p.mkv"), string.Empty);
            var preInstalled = Path.Combine(movieDir, "Example Movie (2020).en.srt");
            File.WriteAllText(preInstalled, "subtitle");

            var renamed = SubtitleInstaller.RenameForImportedVideo(movieDir, "Example Movie", 2020);

            Assert.Equal(1, renamed);
            Assert.False(File.Exists(preInstalled));
            Assert.Equal("subtitle", File.ReadAllText(Path.Combine(movieDir, "Example.Movie.2020.1080p.en.srt")));
        }
        finally
        {
            Directory.Delete(movieDir, recursive: true);
        }
    }

    [Fact]
    public void Install_WithoutLibraryFolder_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => SubtitleInstaller.Install(
            string.Empty,
            "Example Movie",
            2020,
            "English",
            ".srt",
            Array.Empty<byte>()));
    }
}
