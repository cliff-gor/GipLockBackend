namespace GipLock.Application.DTOs;

public record DeviceDto(
    Guid Id,
    string Name,
    DateTime CreatedAt,
    DateTime? LastSeenAt,
    int? BatteryLevel
);
