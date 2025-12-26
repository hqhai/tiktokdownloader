using System.ComponentModel.DataAnnotations;

namespace TikTokDownloader.Models;

/// <summary>
/// Request model for downloading a single TikTok video
/// </summary>
public class DownloadRequest
{
    /// <summary>
    /// TikTok video URL to download
    /// </summary>
    [Required(ErrorMessage = "URL is required")]
    [Url(ErrorMessage = "Invalid URL format")]
    [MaxLength(500, ErrorMessage = "URL too long")]
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// Save video to server instead of just returning URL
    /// </summary>
    public bool SaveToServer { get; set; } = false;

    /// <summary>
    /// Custom file name when saving to server (without extension)
    /// </summary>
    [MaxLength(100, ErrorMessage = "File name too long")]
    [RegularExpression(@"^[a-zA-Z0-9._-]+$", ErrorMessage = "File name contains invalid characters")]
    public string? FileName { get; set; }
}

/// <summary>
/// Request model for batch downloading multiple TikTok videos
/// </summary>
public class BatchDownloadRequest
{
    /// <summary>
    /// List of TikTok video URLs to download
    /// </summary>
    [Required(ErrorMessage = "URLs list is required")]
    [MinLength(1, ErrorMessage = "At least one URL is required")]
    [MaxLength(50, ErrorMessage = "Maximum 50 URLs allowed per batch")]
    public List<string> Urls { get; set; } = new();

    /// <summary>
    /// Save videos to server instead of just returning URLs
    /// </summary>
    public bool SaveToServer { get; set; } = false;
}
