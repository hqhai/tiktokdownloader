using System.Text.RegularExpressions;
using TikTokDownloader.Exceptions;
using TikTokDownloader.Models;

namespace TikTokDownloader.Services;

/// <summary>
/// Service for downloading TikTok videos without watermark
/// </summary>
public partial class TikTokService : ITikTokService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<TikTokService> _logger;
    private const string DefaultEmbedApiUrl = "https://www.tiktok.com/embed/v2/";
    private const string DefaultThirdPartyApiUrl = "https://www.tikwm.com/api/";

    public TikTokService(HttpClient httpClient, ILogger<TikTokService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;

        // Set user agent to avoid being blocked
        _httpClient.DefaultRequestHeaders.Add("User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");

        // Set timeout
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
    }

    public async Task<bool> IsValidTikTokUrlAsync(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        return TikTokUrlRegex().IsMatch(url);
    }

    public async Task<TikTokVideoInfo> GetVideoInfoAsync(string tiktokUrl)
    {
        if (string.IsNullOrWhiteSpace(tiktokUrl))
        {
            throw new InvalidUrlException(tiktokUrl ?? "empty");
        }

        if (!await IsValidTikTokUrlAsync(tiktokUrl))
        {
            throw new InvalidUrlException(tiktokUrl);
        }

        // Extract video ID from URL
        var videoId = ExtractVideoId(tiktokUrl);
        if (string.IsNullOrEmpty(videoId))
        {
            _logger.LogWarning("Could not extract video ID from URL: {Url}", tiktokUrl);
            throw new InvalidUrlException(tiktokUrl);
        }

        // Method 1: Try using TikTok embed API
        var embedResult = await TryGetFromEmbedAsync(videoId);
        if (embedResult != null)
        {
            return embedResult;
        }

        // Method 2: Try using third-party API
        var thirdPartyResult = await TryGetFromThirdPartyAsync(tiktokUrl);
        if (thirdPartyResult != null)
        {
            return thirdPartyResult;
        }

        _logger.LogWarning("Failed to get video info from all methods for URL: {Url}", tiktokUrl);
        throw new VideoNotFoundException(tiktokUrl);
    }

    private async Task<TikTokVideoInfo?> TryGetFromEmbedAsync(string videoId)
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var embedUrl = $"{DefaultEmbedApiUrl}{videoId}";
            var response = await _httpClient.GetAsync(embedUrl, cts.Token);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogDebug("Embed API returned status {Status} for video ID {VideoId}", response.StatusCode, videoId);
                return null;
            }

            var html = await response.Content.ReadAsStringAsync(cts.Token);

            // Parse HTML to find video URL
            var videoUrlMatch = VideoUrlRegex().Match(html);
            if (!videoUrlMatch.Success)
            {
                _logger.LogDebug("Could not find video URL in embed response for video ID {VideoId}", videoId);
                return null;
            }

            var videoUrl = videoUrlMatch.Groups[1].Value;

            // Extract other info
            var descriptionMatch = DescriptionRegex().Match(html);
            var authorMatch = AuthorRegex().Match(html);
            var thumbnailMatch = ThumbnailRegex().Match(html);

            return new TikTokVideoInfo
            {
                VideoUrl = Uri.UnescapeDataString(videoUrl),
                Description = descriptionMatch.Success ? descriptionMatch.Groups[1].Value : "",
                Author = authorMatch.Success ? authorMatch.Groups[1].Value : "",
                ThumbnailUrl = thumbnailMatch.Success ? thumbnailMatch.Groups[1].Value : ""
            };
        }
        catch (OperationCanceledException)
        {
            _logger.LogDebug("Embed API request timed out for video ID {VideoId}", videoId);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting video from embed API for video ID {VideoId}", videoId);
            return null;
        }
    }

    private async Task<TikTokVideoInfo?> TryGetFromThirdPartyAsync(string tiktokUrl)
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            var formData = new Dictionary<string, string>
            {
                { "url", tiktokUrl },
                { "count", "12" },
                { "cursor", "0" },
                { "web", "1" },
                { "hd", "1" }
            };

            var content = new FormUrlEncodedContent(formData);
            var response = await _httpClient.PostAsync(DefaultThirdPartyApiUrl, content, cts.Token);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogDebug("Third-party API returned status {Status} for URL {Url}", response.StatusCode, tiktokUrl);
                return null;
            }

            var jsonResult = await response.Content.ReadAsStringAsync(cts.Token);

            // Parse JSON response manually to avoid extra dependencies
            if (!jsonResult.Contains("\"data\":") || !jsonResult.Contains("\"play\""))
            {
                _logger.LogDebug("Third-party API response missing expected data for URL {Url}", tiktokUrl);
                return null;
            }

            // Extract video URL
            var videoUrlMatch = TikwmVideoRegex().Match(jsonResult);
            var coverMatch = TikwmCoverRegex().Match(jsonResult);
            var authorMatch = TikwmAuthorRegex().Match(jsonResult);
            var descMatch = TikwmDescRegex().Match(jsonResult);

            if (!videoUrlMatch.Success)
            {
                _logger.LogDebug("Could not extract video URL from third-party API response for URL {Url}", tiktokUrl);
                return null;
            }

            return new TikTokVideoInfo
            {
                VideoUrl = videoUrlMatch.Groups[1].Value,
                ThumbnailUrl = coverMatch.Success ? coverMatch.Groups[1].Value : "",
                Author = authorMatch.Success ? authorMatch.Groups[1].Value : "",
                Description = descMatch.Success ? descMatch.Groups[1].Value : ""
            };
        }
        catch (OperationCanceledException)
        {
            _logger.LogDebug("Third-party API request timed out for URL {Url}", tiktokUrl);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting video from third-party API for URL {Url}", tiktokUrl);
            return null;
        }
    }

    private string? ExtractVideoId(string url)
    {
        // Try various patterns to extract video ID
        var patterns = new[]
        {
            @"/video/(\d+)",
            @"/v/(\d+)",
            @"/t/(\w+)",
            @"tiktok\.com/@[\w.-]+/video/(\d+)"
        };

        foreach (var pattern in patterns)
        {
            var match = Regex.Match(url, pattern);
            if (match.Success)
            {
                return match.Groups[1].Value;
            }
        }

        return null;
    }

    [GeneratedRegex(@"tiktok\.com")]
    private static partial Regex TikTokUrlRegex();

    [GeneratedRegex(@"playAddr\s*:\s*['""]([^'""]+)['""]")]
    private static partial Regex VideoUrlRegex();

    [GeneratedRegex(@"<title[^>]*>([^<]+)</title>")]
    private static partial Regex DescriptionRegex();

    [GeneratedRegex(@"""author""\s*:\s*{""?name""?:\s*""([^""]+)""")]
    private static partial Regex AuthorRegex();

    [GeneratedRegex(@"<meta\s+property=""og:image""\s+content=""([^""]+)""")]
    private static partial Regex ThumbnailRegex();

    [GeneratedRegex(@"""play""\s*:\s*""([^""]+)""")]
    private static partial Regex TikwmVideoRegex();

    [GeneratedRegex(@"""cover""\s*:\s*""([^""]+)""")]
    private static partial Regex TikwmCoverRegex();

    [GeneratedRegex(@"""nickname""\s*:\s*{""?""\s*:\s*""([^""]+)""")]
    private static partial Regex TikwmAuthorRegex();

    [GeneratedRegex(@"""title""\s*:\s*""([^""]+)""")]
    private static partial Regex TikwmDescRegex();
}
