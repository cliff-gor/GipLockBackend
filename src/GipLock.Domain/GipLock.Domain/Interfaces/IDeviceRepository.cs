using GipLock.Domain.Entities;

namespace GipLock.Domain.Interfaces;

public interface IDeviceRepository
{
    Task<Device?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Device?> GetByTuyaDevIdAsync(string tuyaDevId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Device>> GetByOwnerIdAsync(Guid ownerId, CancellationToken cancellationToken = default);
    Task<Device> CreateAsync(Device device, CancellationToken cancellationToken = default);
    Task UpdateAsync(Device device, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
