namespace TikTokDownloader.Exceptions;

/// <summary>
/// Base exception for all TikTok Downloader specific errors
/// </summary>
public class TikTokDownloaderException : Exception
{
    public string ErrorCode { get; }

    public TikTokDownloaderException(string message, string errorCode = "TIKTOK_ERROR") : base(message)
    {
        ErrorCode = errorCode;
    }

    public TikTokDownloaderException(string message, Exception innerException, string errorCode = "TIKTOK_ERROR")
        : base(message, innerException)
    {
        ErrorCode = errorCode;
    }
}
