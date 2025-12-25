using Microsoft.AspNetCore.Mvc;
using TikTokDownloader.Models;
using TikTokDownloader.Services;

namespace TikTokDownloader.Controllers;

/// <summary>
/// API tải video TikTok không watermark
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
    /// Tải một video TikTok từ URL
    /// </summary>
    /// <param name="request">Yêu cầu download chứa URL TikTok</param>
    /// <returns>Thông tin video đã tải</returns>
    /// <response code="200">Tải thành công</response>
    /// <response code="400">URL không hợp lệ hoặc không thể tải</response>
    [HttpPost]
    [Produces("application/json")]
    [ProducesResponseType(typeof(DownloadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(DownloadResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<DownloadResponse>> Download([FromBody] DownloadRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Url))
            {
                return BadRequest(new DownloadResponse
                {
                    Success = false,
                    Message = "URL không được để trống"
                });
            }

            if (!await _tiktokService.IsValidTikTokUrlAsync(request.Url))
            {
                return BadRequest(new DownloadResponse
                {
                    Success = false,
                    Message = "URL TikTok không hợp lệ"
                });
            }

            var videoInfo = await _tiktokService.GetVideoInfoAsync(request.Url);

            if (videoInfo == null)
            {
                // Save failed record
                await _historyService.AddRecordAsync(new DownloadRecord
                {
                    TikTokUrl = request.Url,
                    Success = false,
                    ErrorMessage = "Không thể lấy thông tin video"
                });

                return BadRequest(new DownloadResponse
                {
                    Success = false,
                    Message = "Không thể lấy thông tin video. Vui lòng thử lại."
                });
            }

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
                    ? $"Đã lưu video vào server: {savedVideo.FileName}"
                    : "Lấy thông tin video thành công",
                VideoInfo = videoInfo,
                SavedVideoId = savedVideo?.Id,
                SavedFilePath = savedVideo?.FilePath
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing download request");
            return StatusCode(500, new DownloadResponse
            {
                Success = false,
                Message = "Có lỗi xảy ra. Vui lòng thử lại sau."
            });
        }
    }

    /// <summary>
    /// Tải hàng loạt video TikTok từ danh sách URL
    /// </summary>
    /// <param name="request">Yêu cầu batch download chứa danh sách URL</param>
    /// <returns>Kết quả download từng video</returns>
    /// <response code="200">Xử lý hoàn tất</response>
    /// <response code="400">Danh sách URL trống</response>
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
                    Message = "Danh sách URL không được để trống"
                });
            }

            var results = new List<DownloadResult>();
            var validUrls = request.Urls.Where(u => !string.IsNullOrWhiteSpace(u)).Distinct().ToList();

            foreach (var url in validUrls)
            {
                try
                {
                    if (!await _tiktokService.IsValidTikTokUrlAsync(url))
                    {
                        results.Add(new DownloadResult
                        {
                            Url = url,
                            Success = false,
                            Message = "URL không hợp lệ"
                        });
                        continue;
                    }

                    var videoInfo = await _tiktokService.GetVideoInfoAsync(url);

                    if (videoInfo == null)
                    {
                        await _historyService.AddRecordAsync(new DownloadRecord
                        {
                            TikTokUrl = url,
                            Success = false,
                            ErrorMessage = "Không thể lấy thông tin video"
                        });

                        results.Add(new DownloadResult
                        {
                            Url = url,
                            Success = false,
                            Message = "Không thể lấy thông tin video"
                        });
                        continue;
                    }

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
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing URL: {Url}", url);
                    results.Add(new DownloadResult
                    {
                        Url = url,
                        Success = false,
                        Message = "Lỗi khi xử lý URL này"
                    });
                }
            }

            var successCount = results.Count(r => r.Success);

            return Ok(new BatchDownloadResponse
            {
                Success = successCount > 0,
                Message = $"Đã hoàn thành {successCount}/{validUrls.Count} video",
                Results = results
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing batch download request");
            return StatusCode(500, new BatchDownloadResponse
            {
                Success = false,
                Message = "Có lỗi xảy ra. Vui lòng thử lại sau."
            });
        }
    }
}
