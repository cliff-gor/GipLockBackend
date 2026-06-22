using GipLock.Domain.Entities;

namespace GipLock.Domain.Interfaces;

public interface IGuestPassRepository
{
    Task<GuestPass?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IEnumerable<GuestPass>> GetByDeviceIdAsync(Guid deviceId, CancellationToken cancellationToken = default);
    Task<GuestPass> CreateAsync(GuestPass guestPass, CancellationToken cancellationToken = default);
    Task UpdateAsync(GuestPass guestPass, CancellationToken cancellationToken = default);
    Task<IEnumerable<GuestPass>> GetExpiredPassesAsync(CancellationToken cancellationToken = default);
}
