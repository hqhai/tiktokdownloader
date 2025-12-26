namespace TikTokDownloader.Exceptions;

/// <summary>
/// Thrown when file storage operations fail
/// </summary>
public class StorageException : TikTokDownloaderException
{
    public StorageException(string message) : base(message, "STORAGE_ERROR")
    {
    }

    public StorageException(string message, Exception innerException) : base(message, innerException, "STORAGE_ERROR")
    {
    }
}
