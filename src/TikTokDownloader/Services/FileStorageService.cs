using Microsoft.EntityFrameworkCore;
using TikTokDownloader.Data;
using TikTokDownloader.Models;

namespace TikTokDownloader.Services;

public interface IFileStorageService
{
    Task<SavedVideo?> SaveVideoAsync(string videoUrl, string fileName, TikTokVideoInfo videoInfo);
    Task<List<SavedVideo>> GetSavedVideosAsync(int skip = 0, int take = 50);
    Task<SavedVideo?> GetSavedVideoAsync(int id);
    Task<bool> DeleteVideoAsync(int id);
    Task<string?> GetVideoUrlAsync(int id);
}

public class FileStorageService : IFileStorageService
{
    private readonly string _downloadPath;
    private readonly AppDbContext _dbContext;
    private readonly HttpClient _httpClient;
    private readonly ILogger<FileStorageService> _logger;
    private readonly long _maxFileSizeBytes;

    public FileStorageService(
        IConfiguration config,
        AppDbContext dbContext,
        HttpClient httpClient,
        ILogger<FileStorageService> logger)
    {
        var settings = config.GetSection(StorageSettings.SectionName).Get<StorageSettings>()
            ?? new StorageSettings();

        // Support both relative and absolute paths
        _downloadPath = Path.IsPathRooted(settings.DownloadPath)
            ? settings.DownloadPath
            : Path.Combine(Directory.GetCurrentDirectory(), settings.DownloadPath);

        _maxFileSizeBytes = settings.MaxFileSizeMB * 1024 * 1024;
        _dbContext = dbContext;
        _httpClient = httpClient;
        _logger = logger;

        // Ensure directory exists
        Directory.CreateDirectory(_downloadPath);
    }

    public async Task<SavedVideo?> SaveVideoAsync(string videoUrl, string fileName, TikTokVideoInfo videoInfo)
    {
        try
        {
            // Download video
            _logger.LogInformation("Downloading video from {Url}", videoUrl);
            var response = await _httpClient.GetAsync(videoUrl);
            response.EnsureSuccessStatusCode();

            var contentLength = response.Content.Headers.ContentLength ?? 0;
            if (contentLength > _maxFileSizeBytes)
            {
                _logger.LogWarning("File size exceeds limit: {Size} bytes", contentLength);
                return null;
            }

            var videoData = await response.Content.ReadAsByteArrayAsync();

            // Generate unique file name
            var cleanFileName = GetCleanFileName(fileName);
            var extension = Path.GetExtension(cleanFileName);
            if (string.IsNullOrEmpty(extension))
            {
                extension = ".mp4";
            }

            var uniqueFileName = $"{Guid.NewGuid()}{extension}";
            var filePath = Path.Combine(_downloadPath, uniqueFileName);

            // Save to disk
            await File.WriteAllBytesAsync(filePath, videoData);

            // Save to database
            var savedVideo = new SavedVideo
            {
                FileName = cleanFileName,
                FilePath = filePath,
                TikTokUrl = videoInfo.TikTokUrl ?? string.Empty,
                Description = videoInfo.Description,
                Author = videoInfo.Author,
                ThumbnailUrl = videoInfo.ThumbnailUrl,
                FileSize = videoData.Length,
                DownloadedAt = DateTime.UtcNow
            };

            _dbContext.SavedVideos.Add(savedVideo);
            await _dbContext.SaveChangesAsync();

            _logger.LogInformation("Video saved successfully: {FileName}", uniqueFileName);
            return savedVideo;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving video from {Url}", videoUrl);
            return null;
        }
    }

    public async Task<List<SavedVideo>> GetSavedVideosAsync(int skip = 0, int take = 50)
    {
        return await _dbContext.SavedVideos
            .OrderByDescending(v => v.DownloadedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync();
    }

    public async Task<SavedVideo?> GetSavedVideoAsync(int id)
    {
        return await _dbContext.SavedVideos.FindAsync(id);
    }

    public async Task<bool> DeleteVideoAsync(int id)
    {
        var video = await _dbContext.SavedVideos.FindAsync(id);
        if (video == null)
        {
            return false;
        }

        // Delete file from disk
        try
        {
            if (File.Exists(video.FilePath))
            {
                File.Delete(video.FilePath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting file: {Path}", video.FilePath);
        }

        // Delete from database
        _dbContext.SavedVideos.Remove(video);
        await _dbContext.SaveChangesAsync();

        return true;
    }

    public async Task<string?> GetVideoUrlAsync(int id)
    {
        var video = await _dbContext.SavedVideos.FindAsync(id);
        if (video == null || !File.Exists(video.FilePath))
        {
            return null;
        }

        return video.FilePath;
    }

    private string GetCleanFileName(string fileName)
    {
        // Remove invalid characters
        var invalidChars = Path.GetInvalidFileNameChars();
        var cleanName = string.Join("_", fileName.Split(invalidChars));
        return cleanName.Length > 100 ? cleanName[..100] : cleanName;
    }
}
