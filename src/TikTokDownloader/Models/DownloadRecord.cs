using System.ComponentModel.DataAnnotations;

namespace TikTokDownloader.Models;

public class DownloadRecord
{
    [Key]
    public int Id { get; set; }
    public string TikTokUrl { get; set; } = string.Empty;
    public string VideoUrl { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string ThumbnailUrl { get; set; } = string.Empty;
    public DateTime DownloadedAt { get; set; } = DateTime.UtcNow;
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
}
