using GipLock.Application.DTOs;
using GipLock.Domain.Entities;
using GipLock.Domain.Interfaces;

namespace GipLock.Application.Services;

public class GuestPassService
{
    private readonly IGuestPassRepository _guestPassRepository;
    private readonly IDeviceRepository _deviceRepository;
    private readonly ITuyaClient _tuyaClient;

    public GuestPassService(
        IGuestPassRepository guestPassRepository,
        IDeviceRepository deviceRepository,
        ITuyaClient tuyaClient)
    {
        _guestPassRepository = guestPassRepository;
        _deviceRepository = deviceRepository;
        _tuyaClient = tuyaClient;
    }

    public async Task<GuestPassDto> CreateGuestPassAsync(CreateGuestPassRequest request, CancellationToken cancellationToken)
    {
        var device = await _deviceRepository.GetByIdAsync(request.DeviceId, cancellationToken)
            ?? throw new InvalidOperationException("Device not found");

        var passCode = await _tuyaClient.CreateGuestPassAsync(
            device.TuyaDevId,
            request.ValidFrom,
            request.ValidTo,
            cancellationToken);

        var guestPass = await _guestPassRepository.CreateAsync(new GuestPass
        {
            Id = Guid.NewGuid(),
            DeviceId = request.DeviceId,
            PassCode = passCode,
            ValidFrom = request.ValidFrom,
            ValidTo = request.ValidTo,
            IsRevoked = false
        }, cancellationToken);

        return new GuestPassDto(
            guestPass.Id,
            guestPass.DeviceId,
            guestPass.PassCode,
            guestPass.ValidFrom,
            guestPass.ValidTo,
            guestPass.IsRevoked
        );
    }

    public async Task<IEnumerable<GuestPassDto>> GetDeviceGuestPassesAsync(Guid deviceId, CancellationToken cancellationToken)
    {
        var passes = await _guestPassRepository.GetByDeviceIdAsync(deviceId, cancellationToken);
        return passes.Select(p => new GuestPassDto(
            p.Id,
            p.DeviceId,
            p.PassCode,
            p.ValidFrom,
            p.ValidTo,
            p.IsRevoked
        ));
    }
}
