namespace TikTokDownloader.Models;

/// <summary>
/// Represents information about a TikTok video
/// </summary>
public class TikTokVideoInfo
{
    /// <summary>
    /// Original TikTok URL
    /// </summary>
    public string TikTokUrl { get; set; } = string.Empty;

    /// <summary>
    /// Direct URL to the video file (no watermark)
    /// </summary>
    public string VideoUrl { get; set; } = string.Empty;

    /// <summary>
    /// Video description or caption
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Username of the video author
    /// </summary>
    public string Author { get; set; } = string.Empty;

    /// <summary>
    /// URL to the video thumbnail image
    /// </summary>
    public string ThumbnailUrl { get; set; } = string.Empty;

    /// <summary>
    /// URL to the background music audio
    /// </summary>
    public string MusicUrl { get; set; } = string.Empty;
}
