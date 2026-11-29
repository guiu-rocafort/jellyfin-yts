using System;
using System.Collections.Generic;
using System.Text;

namespace Jellyfin.Plugin.YtsTorrents.Subtitles;

/// <summary>
/// Maps the free-form language values returned by subtitle providers to the ISO 639 codes Jellyfin
/// expects in external subtitle filenames (<c>Movie (Year).en.srt</c>). Unknown names fall back to
/// a filesystem-safe slug so a subtitle is still written rather than being dropped.
/// </summary>
public static class SubtitleLanguage
{
    private static readonly Dictionary<string, string> Codes = new(StringComparer.Ordinal)
    {
        ["abkhazian"] = "ab",
        ["albanian"] = "sq",
        ["arabic"] = "ar",
        ["armenian"] = "hy",
        ["azerbaijani"] = "az",
        ["basque"] = "eu",
        ["belarusian"] = "be",
        ["bengali"] = "bn",
        ["big5code"] = "zh",
        ["bosnian"] = "bs",
        ["brazilianportuguese"] = "pt",
        ["brazillianportuguese"] = "pt",
        ["bulgarian"] = "bg",
        ["bulgarianenglish"] = "bg",
        ["burmese"] = "my",
        ["cambodiankhmer"] = "km",
        ["catalan"] = "ca",
        ["chinese"] = "zh",
        ["chinesebgcode"] = "zh",
        ["chinesebilingual"] = "zh",
        ["chinesecantonese"] = "zh",
        ["chinesesimplified"] = "zh",
        ["chinesetraditional"] = "zh",
        ["croatian"] = "hr",
        ["czech"] = "cs",
        ["danish"] = "da",
        ["dutch"] = "nl",
        ["dutchenglish"] = "nl",
        ["english"] = "en",
        ["englishgerman"] = "en",
        ["esperanto"] = "eo",
        ["estonian"] = "et",
        ["farsipersian"] = "fa",
        ["filipino"] = "fil",
        ["finnish"] = "fi",
        ["french"] = "fr",
        ["frenchcanada"] = "fr",
        ["frenchfrance"] = "fr",
        ["gaelician"] = "gl",
        ["galician"] = "gl",
        ["georgian"] = "ka",
        ["german"] = "de",
        ["greek"] = "el",
        ["greenlandic"] = "kl",
        ["hebrew"] = "he",
        ["hindi"] = "hi",
        ["hungarian"] = "hu",
        ["hungarianenglish"] = "hu",
        ["icelandic"] = "is",
        ["indonesian"] = "id",
        ["italian"] = "it",
        ["japanese"] = "ja",
        ["kannada"] = "kn",
        ["kazakh"] = "kk",
        ["khmer"] = "km",
        ["korean"] = "ko",
        ["kurdish"] = "ku",
        ["latvian"] = "lv",
        ["lithuanian"] = "lt",
        ["macedonian"] = "mk",
        ["malay"] = "ms",
        ["malayalam"] = "ml",
        ["manipuri"] = "mni",
        ["mongolian"] = "mn",
        ["nepali"] = "ne",
        ["norwegian"] = "no",
        ["pashto"] = "ps",
        ["persian"] = "fa",
        ["polish"] = "pl",
        ["portuguese"] = "pt",
        ["portuguesebrazil"] = "pt",
        ["portuguesebrazilian"] = "pt",
        ["punjabi"] = "pa",
        ["romanian"] = "ro",
        ["russian"] = "ru",
        ["serbian"] = "sr",
        ["sinhala"] = "si",
        ["slovak"] = "sk",
        ["slovenian"] = "sl",
        ["somali"] = "so",
        ["spanish"] = "es",
        ["spanishlatinamerica"] = "es",
        ["spanishspain"] = "es",
        ["sundanese"] = "su",
        ["swahili"] = "sw",
        ["swedish"] = "sv",
        ["tagalog"] = "tl",
        ["tamil"] = "ta",
        ["telugu"] = "te",
        ["thai"] = "th",
        ["turkish"] = "tr",
        ["ukrainian"] = "uk",
        ["urdu"] = "ur",
        ["vietnamese"] = "vi",
    };

    public static string GetIsoCode(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return "und";
        }

        var normalized = Normalize(language);
        if (normalized.Length == 0)
        {
            return "und";
        }

        return Codes.TryGetValue(normalized, out var code) ? code : normalized;
    }

    private static string Normalize(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            if (char.IsLetterOrDigit(c))
            {
                builder.Append(char.ToLowerInvariant(c));
            }
        }

        return builder.ToString();
    }
}
