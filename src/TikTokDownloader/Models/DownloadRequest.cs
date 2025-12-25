using System.ComponentModel.DataAnnotations;

namespace TikTokDownloader.Models;

public class DownloadRequest
{
    [Required]
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// Lưu video vào server thay vì chỉ trả về URL
    /// </summary>
    public bool SaveToServer { get; set; } = false;

    /// <summary>
    /// Tên file tùy chỉnh khi lưu vào server
    /// </summary>
    public string? FileName { get; set; }
}

public class BatchDownloadRequest
{
    [Required]
    public List<string> Urls { get; set; } = new();

    /// <summary>
    /// Lưu video vào server thay vì chỉ trả về URL
    /// </summary>
    public bool SaveToServer { get; set; } = false;
}
