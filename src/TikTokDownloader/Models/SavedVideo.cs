using System.ComponentModel.DataAnnotations;

namespace TikTokDownloader.Models;

public class SavedVideo
{
    [Key]
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string TikTokUrl { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string ThumbnailUrl { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public DateTime DownloadedAt { get; set; } = DateTime.UtcNow;
}
