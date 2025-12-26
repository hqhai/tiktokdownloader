using Microsoft.AspNetCore.Mvc;
using TikTokDownloader.Exceptions;
using TikTokDownloader.Models;
using TikTokDownloader.Services;

namespace TikTokDownloader.Controllers;

/// <summary>
/// API controller for downloading TikTok videos without watermark
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class DownloadController : ControllerBase
{
    private readonly ITikTokService _tiktokService;
    private readonly IDownloadHistoryService _historyService;
    private readonly IFileStorageService _fileStorageService;
    private readonly ILogger<DownloadController> _logger;

    public DownloadController(
        ITikTokService tiktokService,
        IDownloadHistoryService historyService,
        IFileStorageService fileStorageService,
        ILogger<DownloadController> logger)
    {
        _tiktokService = tiktokService;
        _historyService = historyService;
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    /// <summary>
    /// Download a single TikTok video from URL
    /// </summary>
    /// <param name="request">Download request containing TikTok URL</param>
    /// <returns>Video download result</returns>
    /// <response code="200">Download successful</response>
    /// <response code="400">Invalid URL or download failed</response>
    /// <response code="500">Server error</response>
    [HttpPost]
    [Produces("application/json")]
    [ProducesResponseType(typeof(DownloadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(DownloadResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<DownloadResponse>> Download([FromBody] DownloadRequest request)
    {
        try
        {
            var videoInfo = await _tiktokService.GetVideoInfoAsync(request.Url);
            videoInfo.TikTokUrl = request.Url;

            // Save to server if requested
            SavedVideo? savedVideo = null;
            if (request.SaveToServer)
            {
                var fileName = string.IsNullOrWhiteSpace(request.FileName)
                    ? $"{videoInfo.Author}_{DateTime.UtcNow:yyyyMMdd_HHmmss}"
                    : request.FileName;

                savedVideo = await _fileStorageService.SaveVideoAsync(videoInfo.VideoUrl, fileName, videoInfo);
            }

            // Save successful record
            await _historyService.AddRecordAsync(new DownloadRecord
            {
                TikTokUrl = request.Url,
                VideoUrl = videoInfo.VideoUrl,
                Description = videoInfo.Description,
                Author = videoInfo.Author,
                ThumbnailUrl = videoInfo.ThumbnailUrl,
                Success = true
            });

            return Ok(new DownloadResponse
            {
                Success = true,
                Message = savedVideo != null
                    ? $"Video saved to server: {savedVideo.FileName}"
                    : "Video info retrieved successfully",
                VideoInfo = videoInfo,
                SavedVideoId = savedVideo?.Id,
                SavedFilePath = savedVideo?.FilePath
            });
        }
        catch (InvalidUrlException ex)
        {
            _logger.LogWarning(ex, "Invalid URL provided: {Url}", request.Url);
            await _historyService.AddRecordAsync(new DownloadRecord
            {
                TikTokUrl = request.Url,
                Success = false,
                ErrorMessage = "Invalid TikTok URL"
            });

            return BadRequest(new DownloadResponse
            {
                Success = false,
                Message = "Invalid TikTok URL format"
            });
        }
        catch (VideoNotFoundException ex)
        {
            _logger.LogWarning(ex, "Video not found: {Url}", request.Url);
            await _historyService.AddRecordAsync(new DownloadRecord
            {
                TikTokUrl = request.Url,
                Success = false,
                ErrorMessage = "Video not found or cannot be retrieved"
            });

            return BadRequest(new DownloadResponse
            {
                Success = false,
                Message = "Video not found or cannot be retrieved. Please try again."
            });
        }
        catch (StorageException ex)
        {
            _logger.LogError(ex, "Storage error while downloading: {Url}", request.Url);
            return StatusCode(500, new DownloadResponse
            {
                Success = false,
                Message = "Failed to save video to server"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing download request for URL: {Url}", request.Url);
            await _historyService.AddRecordAsync(new DownloadRecord
            {
                TikTokUrl = request.Url,
                Success = false,
                ErrorMessage = "Internal server error"
            });

            return StatusCode(500, new DownloadResponse
            {
                Success = false,
                Message = "An error occurred. Please try again later."
            });
        }
    }

    /// <summary>
    /// Download multiple TikTok videos from a list of URLs
    /// </summary>
    /// <param name="request">Batch download request containing list of URLs</param>
    /// <returns>Download results for each video</returns>
    /// <response code="200">Processing completed</response>
    /// <response code="400">URL list is empty</response>
    /// <response code="500">Server error</response>
    [HttpPost("batch")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(BatchDownloadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BatchDownloadResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<BatchDownloadResponse>> BatchDownload([FromBody] BatchDownloadRequest request)
    {
        try
        {
            if (request.Urls == null || request.Urls.Count == 0)
            {
                return BadRequest(new BatchDownloadResponse
                {
                    Success = false,
                    Message = "URL list cannot be empty"
                });
            }

            var results = new List<DownloadResult>();
            var validUrls = request.Urls.Where(u => !string.IsNullOrWhiteSpace(u)).Distinct().ToList();

            foreach (var url in validUrls)
            {
                try
                {
                    var videoInfo = await _tiktokService.GetVideoInfoAsync(url);
                    videoInfo.TikTokUrl = url;

                    // Save to server if requested
                    SavedVideo? savedVideo = null;
                    if (request.SaveToServer)
                    {
                        var fileName = $"{videoInfo.Author}_{DateTime.UtcNow:yyyyMMdd_HHmmss}";
                        savedVideo = await _fileStorageService.SaveVideoAsync(videoInfo.VideoUrl, fileName, videoInfo);
                    }

                    await _historyService.AddRecordAsync(new DownloadRecord
                    {
                        TikTokUrl = url,
                        VideoUrl = videoInfo.VideoUrl,
                        Description = videoInfo.Description,
                        Author = videoInfo.Author,
                        ThumbnailUrl = videoInfo.ThumbnailUrl,
                        Success = true
                    });

                    results.Add(new DownloadResult
                    {
                        Url = url,
                        Success = true,
                        VideoInfo = videoInfo,
                        SavedVideoId = savedVideo?.Id
                    });
                }
                catch (InvalidUrlException)
                {
                    results.Add(new DownloadResult
                    {
                        Url = url,
                        Success = false,
                        Message = "Invalid TikTok URL"
                    });
                }
                catch (VideoNotFoundException)
                {
                    results.Add(new DownloadResult
                    {
                        Url = url,
                        Success = false,
                        Message = "Video not found"
                    });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing URL in batch: {Url}", url);
                    results.Add(new DownloadResult
                    {
                        Url = url,
                        Success = false,
                        Message = "Error processing this URL"
                    });
                }
            }

            var successCount = results.Count(r => r.Success);

            return Ok(new BatchDownloadResponse
            {
                Success = successCount > 0,
                Message = $"Completed {successCount}/{validUrls.Count} videos",
                Results = results
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing batch download request");
            return StatusCode(500, new BatchDownloadResponse
            {
                Success = false,
                Message = "An error occurred. Please try again later."
            });
        }
    }
}
