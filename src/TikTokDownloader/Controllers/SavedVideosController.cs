using Microsoft.AspNetCore.Mvc;
using TikTokDownloader.Models;
using TikTokDownloader.Services;

namespace TikTokDownloader.Controllers;

/// <summary>
/// API quản lý video đã lưu trên server
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class SavedVideosController : ControllerBase
{
    private readonly IFileStorageService _fileStorageService;
    private readonly ILogger<SavedVideosController> _logger;

    public SavedVideosController(
        IFileStorageService fileStorageService,
        ILogger<SavedVideosController> logger)
    {
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    /// <summary>
    /// Lấy danh sách video đã lưu trên server
    /// </summary>
    /// <param name="skip">Số bản ghi bỏ qua</param>
    /// <param name="take">Số bản ghi lấy</param>
    /// <returns>Danh sách video đã lưu</returns>
    [HttpGet]
    [Produces("application/json")]
    [ProducesResponseType(typeof(List<SavedVideo>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<List<SavedVideo>>> GetSavedVideos([FromQuery] int skip = 0, [FromQuery] int take = 50)
    {
        try
        {
            var videos = await _fileStorageService.GetSavedVideosAsync(skip, take);
            return Ok(videos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting saved videos");
            return StatusCode(500, new { message = "Có lỗi xảy ra" });
        }
    }

    /// <summary>
    /// Tải về một video đã lưu trên server
    /// </summary>
    /// <param name="id">ID video</param>
    /// <returns>File video</returns>
    [HttpGet("{id}/download")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DownloadVideo(int id)
    {
        try
        {
            var video = await _fileStorageService.GetSavedVideoAsync(id);
            if (video == null)
            {
                return NotFound(new { message = "Không tìm thấy video" });
            }

            if (!System.IO.File.Exists(video.FilePath))
            {
                return NotFound(new { message = "File không tồn tại trên server" });
            }

            var fileBytes = await System.IO.File.ReadAllBytesAsync(video.FilePath);
            return File(fileBytes, "video/mp4", video.FileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading video {Id}", id);
            return StatusCode(500, new { message = "Có lỗi xảy ra" });
        }
    }

    /// <summary>
    /// Xóa một video đã lưu
    /// </summary>
    /// <param name="id">ID video cần xóa</param>
    /// <returns>Kết quả xóa</returns>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> DeleteVideo(int id)
    {
        try
        {
            var result = await _fileStorageService.DeleteVideoAsync(id);
            if (!result)
            {
                return NotFound(new { message = "Không tìm thấy video" });
            }
            return Ok(new { message = "Đã xóa video thành công" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting video {Id}", id);
            return StatusCode(500, new { message = "Có lỗi xảy ra" });
        }
    }

    /// <summary>
    /// Lấy thông tin chi tiết một video
    /// </summary>
    /// <param name="id">ID video</param>
    /// <returns>Thông tin video</returns>
    [HttpGet("{id}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(SavedVideo), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<SavedVideo>> GetVideo(int id)
    {
        try
        {
            var video = await _fileStorageService.GetSavedVideoAsync(id);
            if (video == null)
            {
                return NotFound(new { message = "Không tìm thấy video" });
            }
            return Ok(video);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting video {Id}", id);
            return StatusCode(500, new { message = "Có lỗi xảy ra" });
        }
    }
}
