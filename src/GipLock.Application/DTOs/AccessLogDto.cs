namespace GipLock.Application.DTOs;

public record AccessLogDto(
    long Id,
    Guid DeviceId,
    string DeviceName,
    Guid? UserId,
    string? UserEmail,
    DateTime Timestamp,
    string TriggerType,
    bool Success,
    string? Details
);
