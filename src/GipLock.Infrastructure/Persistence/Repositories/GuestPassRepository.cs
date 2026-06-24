using GipLock.Domain.Entities;
using GipLock.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GipLock.Infrastructure.Persistence.Repositories;

public class GuestPassRepository : IGuestPassRepository
{
    private readonly AppDbContext _context;

    public GuestPassRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<GuestPass?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.GuestPasses
            .Include(gp => gp.Device)
            .FirstOrDefaultAsync(gp => gp.Id == id, cancellationToken);
    }

    public async Task<IEnumerable<GuestPass>> GetByDeviceIdAsync(Guid deviceId, CancellationToken cancellationToken = default)
    {
        return await _context.GuestPasses
            .Where(gp => gp.DeviceId == deviceId)
            .OrderByDescending(gp => gp.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<GuestPass> CreateAsync(GuestPass guestPass, CancellationToken cancellationToken = default)
    {
        _context.GuestPasses.Add(guestPass);
        await _context.SaveChangesAsync(cancellationToken);
        return guestPass;
    }

    public async Task UpdateAsync(GuestPass guestPass, CancellationToken cancellationToken = default)
    {
        _context.GuestPasses.Update(guestPass);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IEnumerable<GuestPass>> GetExpiredPassesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.GuestPasses
            .Where(gp => gp.ValidTo < DateTime.UtcNow && !gp.IsRevoked)
            .ToListAsync(cancellationToken);
    }
}
