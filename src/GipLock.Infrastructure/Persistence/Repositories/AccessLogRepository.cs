using GipLock.Domain.Entities;
using GipLock.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GipLock.Infrastructure.Persistence.Repositories;

public class AccessLogRepository : IAccessLogRepository
{
    private readonly AppDbContext _context;

    public AccessLogRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<AccessLog> CreateAsync(AccessLog log, CancellationToken cancellationToken = default)
    {
        _context.AccessLogs.Add(log);
        await _context.SaveChangesAsync(cancellationToken);
        return log;
    }

    public async Task<IEnumerable<AccessLog>> GetByDeviceIdAsync(Guid deviceId, int skip, int take, CancellationToken cancellationToken = default)
    {
        return await _context.AccessLogs
            .Include(l => l.Device)
            .Include(l => l.User)
            .Where(l => l.DeviceId == deviceId)
            .OrderByDescending(l => l.Timestamp)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<AccessLog>> GetByUserIdAsync(Guid userId, int skip, int take, CancellationToken cancellationToken = default)
    {
        return await _context.AccessLogs
            .Include(l => l.Device)
            .Include(l => l.User)
            .Where(l => l.UserId == userId)
            .OrderByDescending(l => l.Timestamp)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}
