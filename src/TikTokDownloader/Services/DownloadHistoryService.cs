using Microsoft.EntityFrameworkCore;
using TikTokDownloader.Data;
using TikTokDownloader.Models;

namespace TikTokDownloader.Services;

public interface IDownloadHistoryService
{
    Task<List<DownloadRecord>> GetHistoryAsync(int skip = 0, int take = 50);
    Task<DownloadRecord?> AddRecordAsync(DownloadRecord record);
    Task<bool> DeleteRecordAsync(int id);
    Task<bool> DeleteAllAsync();
}

public class DownloadHistoryService : IDownloadHistoryService
{
    private readonly AppDbContext _context;

    public DownloadHistoryService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<DownloadRecord>> GetHistoryAsync(int skip = 0, int take = 50)
    {
        return await _context.DownloadRecords
            .OrderByDescending(r => r.DownloadedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync();
    }

    public async Task<DownloadRecord?> AddRecordAsync(DownloadRecord record)
    {
        _context.DownloadRecords.Add(record);
        await _context.SaveChangesAsync();
        return record;
    }

    public async Task<bool> DeleteRecordAsync(int id)
    {
        var record = await _context.DownloadRecords.FindAsync(id);
        if (record == null)
        {
            return false;
        }

        _context.DownloadRecords.Remove(record);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAllAsync()
    {
        var allRecords = await _context.DownloadRecords.ToListAsync();
        _context.DownloadRecords.RemoveRange(allRecords);
        await _context.SaveChangesAsync();
        return true;
    }
}
