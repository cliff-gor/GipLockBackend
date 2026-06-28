using FluentAssertions;
using GipLock.Application.Services;
using GipLock.Domain.Entities;
using GipLock.Domain.Enums;
using GipLock.Domain.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Moq;

namespace GipLock.Application.Tests.Services;

public class DeviceManagementServiceTests
{
    private readonly Mock<IDeviceRepository> _deviceRepositoryMock;
    private readonly Mock<IAccessLogRepository> _accessLogRepositoryMock;
    private readonly Mock<ITuyaClient> _tuyaClientMock;
    private readonly IMemoryCache _memoryCache;
    private readonly DeviceManagementService _service;

    public DeviceManagementServiceTests()
    {
        _deviceRepositoryMock = new Mock<IDeviceRepository>();
        _accessLogRepositoryMock = new Mock<IAccessLogRepository>();
        _tuyaClientMock = new Mock<ITuyaClient>();
        _memoryCache = new MemoryCache(new MemoryCacheOptions());
        _service = new DeviceManagementService(
            _deviceRepositoryMock.Object,
            _accessLogRepositoryMock.Object,
            _tuyaClientMock.Object,
            _memoryCache);
    }

    [Fact]
    public async Task GetUserDevicesAsync_ShouldReturnDevicesForUser()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var devices = new List<Device>
        {
            new() { Id = Guid.NewGuid(), Name = "Front Door", OwnerId = userId, CreatedAt = DateTime.UtcNow },
            new() { Id = Guid.NewGuid(), Name = "Back Door", OwnerId = userId, CreatedAt = DateTime.UtcNow }
        };

        _deviceRepositoryMock
            .Setup(x => x.GetByOwnerIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(devices);

        // Act
        var result = await _service.GetUserDevicesAsync(userId, CancellationToken.None);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(d => d.Name == "Front Door");
        result.Should().Contain(d => d.Name == "Back Door");
        _deviceRepositoryMock.Verify(x => x.GetByOwnerIdAsync(userId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetDeviceStatusAsync_ShouldReturnStatus_AndUpdateDeviceInfo()
    {
        // Arrange
        var deviceId = Guid.NewGuid();
        var device = new Device
        {
            Id = deviceId,
            Name = "Test Lock",
            TuyaDevId = "test-tuya-id",
            OwnerId = Guid.NewGuid()
        };

        var tuyaStatus = new TuyaDeviceStatus(true, 85, DateTime.UtcNow);

        _deviceRepositoryMock
            .Setup(x => x.GetByIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(device);

        _tuyaClientMock
            .Setup(x => x.GetDeviceStatusAsync("test-tuya-id", It.IsAny<CancellationToken>()))
            .ReturnsAsync(tuyaStatus);

        // Act
        var result = await _service.GetDeviceStatusAsync(deviceId, CancellationToken.None);

        // Assert
        result.DeviceId.Should().Be(deviceId);
        result.Name.Should().Be("Test Lock");
        result.IsOnline.Should().BeTrue();
        result.BatteryLevel.Should().Be(85);
        _deviceRepositoryMock.Verify(x => x.UpdateAsync(It.Is<Device>(d => d.BatteryLevel == 85), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetDeviceStatusAsync_ShouldThrow_WhenDeviceNotFound()
    {
        // Arrange
        var deviceId = Guid.NewGuid();

        _deviceRepositoryMock
            .Setup(x => x.GetByIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Device?)null);

        // Act
        var act = async () => await _service.GetDeviceStatusAsync(deviceId, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Device not found");
    }

    [Fact]
    public async Task UnlockDeviceAsync_ShouldSucceed_WhenWithinWakeWindow()
    {
        // Arrange
        var deviceId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var device = new Device
        {
            Id = deviceId,
            Name = "Test Lock",
            TuyaDevId = "test-tuya-id",
            OwnerId = Guid.NewGuid()
        };

        // Record wake within window
        _service.RecordDeviceWake(deviceId);

        _deviceRepositoryMock
            .Setup(x => x.GetByIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(device);

        _tuyaClientMock
            .Setup(x => x.UnlockDeviceAsync("test-tuya-id", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _service.UnlockDeviceAsync(deviceId, userId, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        _accessLogRepositoryMock.Verify(x => x.CreateAsync(
            It.Is<AccessLog>(log =>
                log.DeviceId == deviceId &&
                log.UserId == userId &&
                log.TriggerType == TriggerType.App &&
                log.Success == true),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UnlockDeviceAsync_ShouldThrow_WhenOutsideWakeWindow()
    {
        // Arrange
        var deviceId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        // No wake recorded, so device is sleeping

        // Act
        var act = async () => await _service.UnlockDeviceAsync(deviceId, userId, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Device is in deep sleep. Wake window expired.");
    }

    [Fact]
    public async Task UnlockDeviceAsync_ShouldLogFailure_WhenTuyaUnlockFails()
    {
        // Arrange
        var deviceId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var device = new Device
        {
            Id = deviceId,
            Name = "Test Lock",
            TuyaDevId = "test-tuya-id",
            OwnerId = Guid.NewGuid()
        };

        _service.RecordDeviceWake(deviceId);

        _deviceRepositoryMock
            .Setup(x => x.GetByIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(device);

        _tuyaClientMock
            .Setup(x => x.UnlockDeviceAsync("test-tuya-id", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _service.UnlockDeviceAsync(deviceId, userId, CancellationToken.None);

        // Assert
        result.Should().BeFalse();
        _accessLogRepositoryMock.Verify(x => x.CreateAsync(
            It.Is<AccessLog>(log =>
                log.Success == false &&
                log.Details == "Unlock failed"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAccessLogsAsync_ShouldReturnPaginatedLogs()
    {
        // Arrange
        var deviceId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var device = new Device { Id = deviceId, Name = "Test Lock", OwnerId = Guid.NewGuid() };
        var user = new User { Id = userId, Email = "test@example.com", PasswordHash = "hash", Role = "User" };

        var logs = new List<AccessLog>
        {
            new() { Id = 1, DeviceId = deviceId, Device = device, UserId = userId, User = user, TriggerType = TriggerType.App, Success = true, Timestamp = DateTime.UtcNow },
            new() { Id = 2, DeviceId = deviceId, Device = device, UserId = null, User = null, TriggerType = TriggerType.Fingerprint, Success = true, Timestamp = DateTime.UtcNow }
        };

        _accessLogRepositoryMock
            .Setup(x => x.GetByDeviceIdAsync(deviceId, 0, 50, It.IsAny<CancellationToken>()))
            .ReturnsAsync(logs);

        // Act
        var result = await _service.GetAccessLogsAsync(deviceId, 0, 50, CancellationToken.None);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(log => log.TriggerType == "App" && log.UserEmail == "test@example.com");
        result.Should().Contain(log => log.TriggerType == "Fingerprint" && log.UserEmail == null);
    }

    [Fact]
    public void RecordDeviceWake_ShouldCacheWakeTime()
    {
        // Arrange
        var deviceId = Guid.NewGuid();

        // Act
        _service.RecordDeviceWake(deviceId);

        // Assert
        var cacheKey = $"device_wake_{deviceId}";
        _memoryCache.TryGetValue(cacheKey, out DateTime cachedTime).Should().BeTrue();
        cachedTime.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }
}
