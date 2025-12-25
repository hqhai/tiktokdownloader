using Microsoft.AspNetCore.Mvc;
using TikTokDownloader.Models;
using TikTokDownloader.Services;

namespace TikTokDownloader.Controllers;

/// <summary>
/// API quản lý lịch sử download
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class HistoryController : ControllerBase
{
    private readonly IDownloadHistoryService _historyService;
    private readonly ILogger<HistoryController> _logger;

    public HistoryController(
        IDownloadHistoryService historyService,
        ILogger<HistoryController> logger)
    {
        _historyService = historyService;
        _logger = logger;
    }

    /// <summary>
    /// Lấy danh sách lịch sử download
    /// </summary>
    /// <param name="skip">Số bản ghi bỏ qua (mặc định: 0)</param>
    /// <param name="take">Số bản ghi lấy (mặc định: 50)</param>
    /// <returns>Danh sách lịch sử download</returns>
    [HttpGet]
    [Produces("application/json")]
    [ProducesResponseType(typeof(List<DownloadRecord>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<List<DownloadRecord>>> GetHistory([FromQuery] int skip = 0, [FromQuery] int take = 50)
    {
        try
        {
            var history = await _historyService.GetHistoryAsync(skip, take);
            return Ok(history);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting download history");
            return StatusCode(500, new { message = "Có lỗi xảy ra khi lấy lịch sử" });
        }
    }

    /// <summary>
    /// Xóa một bản ghi lịch sử
    /// </summary>
    /// <param name="id">ID bản ghi cần xóa</param>
    /// <returns>Kết quả xóa</returns>
    /// <response code="200">Xóa thành công</response>
    /// <response code="404">Không tìm thấy bản ghi</response>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> DeleteRecord(int id)
    {
        try
        {
            var result = await _historyService.DeleteRecordAsync(id);
            if (!result)
            {
                return NotFound(new { message = "Không tìm thấy bản ghi" });
            }
            return Ok(new { message = "Đã xóa bản ghi thành công" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting record {Id}", id);
            return StatusCode(500, new { message = "Có lỗi xảy ra khi xóa bản ghi" });
        }
    }

    /// <summary>
    /// Xóa toàn bộ lịch sử download
    /// </summary>
    /// <returns>Kết quả xóa</returns>
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> DeleteAll()
    {
        try
        {
            await _historyService.DeleteAllAsync();
            return Ok(new { message = "Đã xóa toàn bộ lịch sử" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting all history");
            return StatusCode(500, new { message = "Có lỗi xảy ra khi xóa lịch sử" });
        }
    }
}
