namespace TikTokDownloader.Models;

public class DownloadResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public TikTokVideoInfo? VideoInfo { get; set; }
    public int? SavedVideoId { get; set; }
    public string? SavedFilePath { get; set; }
}

public class BatchDownloadResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public List<DownloadResult> Results { get; set; } = new();
}

public class DownloadResult
{
    public string Url { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? Message { get; set; }
    public TikTokVideoInfo? VideoInfo { get; set; }
    public int? SavedVideoId { get; set; }
}
