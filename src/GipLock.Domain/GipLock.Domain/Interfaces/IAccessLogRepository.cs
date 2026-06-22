using GipLock.Domain.Entities;

namespace GipLock.Domain.Interfaces;

public interface IAccessLogRepository
{
    Task<AccessLog> CreateAsync(AccessLog log, CancellationToken cancellationToken = default);
    Task<IEnumerable<AccessLog>> GetByDeviceIdAsync(Guid deviceId, int skip, int take, CancellationToken cancellationToken = default);
    Task<IEnumerable<AccessLog>> GetByUserIdAsync(Guid userId, int skip, int take, CancellationToken cancellationToken = default);
}
