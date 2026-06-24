using GipLock.Domain.Entities;
using GipLock.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GipLock.Infrastructure.Persistence.Repositories;

public class DeviceRepository : IDeviceRepository
{
    private readonly AppDbContext _context;

    public DeviceRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Device?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Devices
            .Include(d => d.Owner)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
    }

    public async Task<Device?> GetByTuyaDevIdAsync(string tuyaDevId, CancellationToken cancellationToken = default)
    {
        return await _context.Devices
            .Include(d => d.Owner)
            .FirstOrDefaultAsync(d => d.TuyaDevId == tuyaDevId, cancellationToken);
    }

    public async Task<IEnumerable<Device>> GetByOwnerIdAsync(Guid ownerId, CancellationToken cancellationToken = default)
    {
        return await _context.Devices
            .Where(d => d.OwnerId == ownerId)
            .ToListAsync(cancellationToken);
    }

    public async Task<Device> CreateAsync(Device device, CancellationToken cancellationToken = default)
    {
        _context.Devices.Add(device);
        await _context.SaveChangesAsync(cancellationToken);
        return device;
    }

    public async Task UpdateAsync(Device device, CancellationToken cancellationToken = default)
    {
        device.LastSeenAt = DateTime.UtcNow;
        _context.Devices.Update(device);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var device = await _context.Devices.FindAsync([id], cancellationToken);
        if (device != null)
        {
            _context.Devices.Remove(device);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
