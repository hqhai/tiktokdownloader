namespace TikTokDownloader.Exceptions;

/// <summary>
/// Thrown when a TikTok video cannot be found or retrieved
/// </summary>
public class VideoNotFoundException : TikTokDownloaderException
{
    public string? TikTokUrl { get; }

    public VideoNotFoundException(string url) : base(
        $"Video not found or cannot be retrieved from URL: {url}",
        "VIDEO_NOT_FOUND")
    {
        TikTokUrl = url;
    }

    public VideoNotFoundException(string url, Exception innerException) : base(
        $"Video not found or cannot be retrieved from URL: {url}",
        innerException,
        "VIDEO_NOT_FOUND")
    {
        TikTokUrl = url;
    }
}
