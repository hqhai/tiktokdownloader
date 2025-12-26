using TikTokDownloader.Models;
using TikTokDownloader.Exceptions;

namespace TikTokDownloader.Services;

/// <summary>
/// Interface for TikTok video download service
/// </summary>
public interface ITikTokService
{
    /// <summary>
    /// Gets video information from a TikTok URL
    /// </summary>
    /// <param name="tiktokUrl">The TikTok video URL</param>
    /// <returns>Video information</returns>
    /// <exception cref="InvalidUrlException">Thrown when URL is invalid</exception>
    /// <exception cref="VideoNotFoundException">Thrown when video cannot be found</exception>
    Task<TikTokVideoInfo> GetVideoInfoAsync(string tiktokUrl);

    /// <summary>
    /// Validates if the URL is a valid TikTok URL
    /// </summary>
    /// <param name="url">URL to validate</param>
    /// <returns>True if valid TikTok URL, false otherwise</returns>
    Task<bool> IsValidTikTokUrlAsync(string url);
}
