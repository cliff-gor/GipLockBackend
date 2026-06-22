namespace GipLock.Domain.Interfaces;

public interface ITuyaClient
{
    Task<bool> UnlockDeviceAsync(string deviceId, CancellationToken cancellationToken = default);
    Task<TuyaDeviceStatus> GetDeviceStatusAsync(string deviceId, CancellationToken cancellationToken = default);
    Task<string> CreateGuestPassAsync(string deviceId, DateTime validFrom, DateTime validTo, CancellationToken cancellationToken = default);
}

public record TuyaDeviceStatus(
    bool IsOnline,
    int? BatteryLevel,
    DateTime? LastSeen
);
