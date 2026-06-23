namespace GipLock.Application.DTOs;

public record LockStatusDto(
    Guid DeviceId,
    string Name,
    bool IsOnline,
    int? BatteryLevel,
    DateTime? LastSeen
);
