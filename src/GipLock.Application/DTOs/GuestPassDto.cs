namespace GipLock.Application.DTOs;

public record GuestPassDto(
    Guid Id,
    Guid DeviceId,
    string PassCode,
    DateTime ValidFrom,
    DateTime ValidTo,
    bool IsRevoked
);

public record CreateGuestPassRequest(
    Guid DeviceId,
    DateTime ValidFrom,
    DateTime ValidTo
);
