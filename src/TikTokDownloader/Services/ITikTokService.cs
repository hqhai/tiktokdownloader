using TikTokDownloader.Models;

namespace TikTokDownloader.Services;

public interface ITikTokService
{
    Task<TikTokVideoInfo?> GetVideoInfoAsync(string tiktokUrl);
    Task<bool> IsValidTikTokUrlAsync(string url);
}
