using System;

namespace Jellyfin.Plugin.YtsTorrents.Subtitles;

public class YifyUnavailableException : Exception
{
    public YifyUnavailableException(string message)
        : base(message)
    {
    }

    public YifyUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
