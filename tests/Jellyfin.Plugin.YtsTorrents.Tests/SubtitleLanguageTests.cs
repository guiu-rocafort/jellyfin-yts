using Jellyfin.Plugin.YtsTorrents.Subtitles;

namespace Jellyfin.Plugin.YtsTorrents.Tests;

public class SubtitleLanguageTests
{
    [Theory]
    [InlineData("English", "en")]
    [InlineData("english", "en")]
    [InlineData("Brazilian Portuguese", "pt")]
    [InlineData("brazilian_portuguese", "pt")]
    [InlineData("Farsi/Persian", "fa")]
    [InlineData("Chinese (Traditional)", "zh")]
    [InlineData("Spanish (Latin America)", "es")]
    public void GetIsoCode_MapsKnownLanguages(string language, string expected)
    {
        Assert.Equal(expected, SubtitleLanguage.GetIsoCode(language));
    }

    [Fact]
    public void GetIsoCode_OnEmpty_ReturnsUndefined()
    {
        Assert.Equal("und", SubtitleLanguage.GetIsoCode(" "));
    }

    [Fact]
    public void GetIsoCode_OnUnknownLanguage_ReturnsFilesystemSafeSlug()
    {
        Assert.Equal("klingon", SubtitleLanguage.GetIsoCode("Klingon!"));
    }
}
