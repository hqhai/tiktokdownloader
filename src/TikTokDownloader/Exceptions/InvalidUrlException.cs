namespace TikTokDownloader.Exceptions;

/// <summary>
/// Thrown when the provided URL is not a valid TikTok URL
/// </summary>
public class InvalidUrlException : TikTokDownloaderException
{
    public string? Url { get; }

    public InvalidUrlException(string url) : base(
        $"The URL is not a valid TikTok URL: {url}",
        "INVALID_URL")
    {
        Url = url;
    }
}
