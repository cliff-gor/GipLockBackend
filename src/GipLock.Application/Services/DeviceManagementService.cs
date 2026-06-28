using GipLock.Application.DTOs;
using GipLock.Domain.Entities;
using GipLock.Domain.Enums;
using GipLock.Domain.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace GipLock.Application.Services;

public class DeviceManagementService
{
    private readonly IDeviceRepository _deviceRepository;
    private readonly IAccessLogRepository _accessLogRepository;
    private readonly ITuyaClient _tuyaClient;
    private readonly IMemoryCache _cache;
    private const int DeviceWakeWindowSeconds = 60;

    public DeviceManagementService(
        IDeviceRepository deviceRepository,
        IAccessLogRepository accessLogRepository,
        ITuyaClient tuyaClient,
        IMemoryCache cache)
    {
        _deviceRepository = deviceRepository;
        _accessLogRepository = accessLogRepository;
        _tuyaClient = tuyaClient;
        _cache = cache;
    }

    public async Task<IEnumerable<DeviceDto>> GetUserDevicesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var devices = await _deviceRepository.GetByOwnerIdAsync(userId, cancellationToken);
        return devices.Select(d => new DeviceDto(
            d.Id,
            d.Name,
            d.CreatedAt,
            d.LastSeenAt,
            d.BatteryLevel
        ));
    }

    public async Task<LockStatusDto> GetDeviceStatusAsync(Guid deviceId, CancellationToken cancellationToken)
    {
        var device = await _deviceRepository.GetByIdAsync(deviceId, cancellationToken)
            ?? throw new InvalidOperationException("Device not found");

        var status = await _tuyaClient.GetDeviceStatusAsync(device.TuyaDevId, cancellationToken);

        if (status.BatteryLevel.HasValue || status.LastSeen.HasValue)
        {
            device.BatteryLevel = status.BatteryLevel;
            device.LastSeenAt = status.LastSeen;
            await _deviceRepository.UpdateAsync(device, cancellationToken);
        }

        return new LockStatusDto(
            device.Id,
            device.Name,
            status.IsOnline,
            status.BatteryLevel,
            status.LastSeen
        );
    }

    public async Task<bool> UnlockDeviceAsync(Guid deviceId, Guid userId, CancellationToken cancellationToken)
    {
        var cacheKey = $"device_wake_{deviceId}";

        if (!_cache.TryGetValue<DateTime>(cacheKey, out var lastWakeTime) ||
            (DateTime.UtcNow - lastWakeTime).TotalSeconds > DeviceWakeWindowSeconds)
        {
            throw new InvalidOperationException("Device is in deep sleep. Wake window expired.");
        }

        var device = await _deviceRepository.GetByIdAsync(deviceId, cancellationToken)
            ?? throw new InvalidOperationException("Device not found");

        var success = await _tuyaClient.UnlockDeviceAsync(device.TuyaDevId, cancellationToken);

        await _accessLogRepository.CreateAsync(new AccessLog
        {
            DeviceId = deviceId,
            UserId = userId,
            TriggerType = TriggerType.App,
            Success = success,
            Details = success ? "Unlocked via mobile app" : "Unlock failed"
        }, cancellationToken);

        return success;
    }

    public void RecordDeviceWake(Guid deviceId)
    {
        var cacheKey = $"device_wake_{deviceId}";
        _cache.Set(cacheKey, DateTime.UtcNow, TimeSpan.FromSeconds(DeviceWakeWindowSeconds));
    }

    public async Task<IEnumerable<AccessLogDto>> GetAccessLogsAsync(Guid deviceId, int skip, int take, CancellationToken cancellationToken)
    {
        var logs = await _accessLogRepository.GetByDeviceIdAsync(deviceId, skip, take, cancellationToken);

        return logs.Select(log => new AccessLogDto(
            log.Id,
            log.DeviceId,
            log.Device.Name,
            log.UserId,
            log.User?.Email,
            log.Timestamp,
            log.TriggerType.ToString(),
            log.Success,
            log.Details
        ));
    }
}
