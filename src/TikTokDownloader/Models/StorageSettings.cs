using System.ComponentModel.DataAnnotations;

namespace TikTokDownloader.Models;

/// <summary>
/// Configuration settings for file storage
/// </summary>
public class StorageSettings
{
    public const string SectionName = "Storage";

    /// <summary>
    /// Directory path for saving downloaded videos
    /// </summary>
    [Required]
    [RegularExpression(@"^[a-zA-Z0-9_\\\/\-\.]+$", ErrorMessage = "Path contains invalid characters")]
    public string DownloadPath { get; set; } = "Downloads";

    /// <summary>
    /// Maximum file size in megabytes (1-500MB)
    /// </summary>
    [Range(1, 500, ErrorMessage = "Max file size must be between 1 and 500 MB")]
    public int MaxFileSizeMB { get; set; } = 100;
}
