namespace TikTokDownloader.Models;

public class StorageSettings
{
    public const string SectionName = "Storage";
    public string DownloadPath { get; set; } = "Downloads";
    public int MaxFileSizeMB { get; set; } = 100;
}
