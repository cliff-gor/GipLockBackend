using FluentAssertions;
using GipLock.Application.DTOs;
using GipLock.Application.Services;
using GipLock.Domain.Entities;
using GipLock.Domain.Interfaces;
using Moq;

namespace GipLock.Application.Tests.Services;

public class GuestPassServiceTests
{
    private readonly Mock<IGuestPassRepository> _guestPassRepositoryMock;
    private readonly Mock<IDeviceRepository> _deviceRepositoryMock;
    private readonly Mock<ITuyaClient> _tuyaClientMock;
    private readonly GuestPassService _service;

    public GuestPassServiceTests()
    {
        _guestPassRepositoryMock = new Mock<IGuestPassRepository>();
        _deviceRepositoryMock = new Mock<IDeviceRepository>();
        _tuyaClientMock = new Mock<ITuyaClient>();
        _service = new GuestPassService(
            _guestPassRepositoryMock.Object,
            _deviceRepositoryMock.Object,
            _tuyaClientMock.Object);
    }

    [Fact]
    public async Task CreateGuestPassAsync_ShouldCreatePassSuccessfully()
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

        var request = new CreateGuestPassRequest(
            deviceId,
            DateTime.UtcNow.AddHours(1),
            DateTime.UtcNow.AddHours(5));

        var expectedPassCode = "123456";

        _deviceRepositoryMock
            .Setup(x => x.GetByIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(device);

        _tuyaClientMock
            .Setup(x => x.CreateGuestPassAsync(
                "test-tuya-id",
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedPassCode);

        _guestPassRepositoryMock
            .Setup(x => x.CreateAsync(It.IsAny<GuestPass>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GuestPass gp, CancellationToken ct) => gp);

        // Act
        var result = await _service.CreateGuestPassAsync(request, CancellationToken.None);

        // Assert
        result.DeviceId.Should().Be(deviceId);
        result.PassCode.Should().Be(expectedPassCode);
        result.IsRevoked.Should().BeFalse();
        result.ValidFrom.Should().BeCloseTo(request.ValidFrom, TimeSpan.FromSeconds(1));
        result.ValidTo.Should().BeCloseTo(request.ValidTo, TimeSpan.FromSeconds(1));

        _tuyaClientMock.Verify(x => x.CreateGuestPassAsync(
            "test-tuya-id",
            It.IsAny<DateTime>(),
            It.IsAny<DateTime>(),
            It.IsAny<CancellationToken>()), Times.Once);

        _guestPassRepositoryMock.Verify(x => x.CreateAsync(
            It.Is<GuestPass>(gp =>
                gp.DeviceId == deviceId &&
                gp.PassCode == expectedPassCode &&
                gp.IsRevoked == false),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateGuestPassAsync_ShouldThrow_WhenDeviceNotFound()
    {
        // Arrange
        var deviceId = Guid.NewGuid();
        var request = new CreateGuestPassRequest(
            deviceId,
            DateTime.UtcNow.AddHours(1),
            DateTime.UtcNow.AddHours(5));

        _deviceRepositoryMock
            .Setup(x => x.GetByIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Device?)null);

        // Act
        var act = async () => await _service.CreateGuestPassAsync(request, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Device not found");
    }

    [Fact]
    public async Task GetDeviceGuestPassesAsync_ShouldReturnAllPassesForDevice()
    {
        // Arrange
        var deviceId = Guid.NewGuid();
        var passes = new List<GuestPass>
        {
            new()
            {
                Id = Guid.NewGuid(),
                DeviceId = deviceId,
                PassCode = "123456",
                ValidFrom = DateTime.UtcNow,
                ValidTo = DateTime.UtcNow.AddHours(4),
                IsRevoked = false,
                CreatedAt = DateTime.UtcNow
            },
            new()
            {
                Id = Guid.NewGuid(),
                DeviceId = deviceId,
                PassCode = "789012",
                ValidFrom = DateTime.UtcNow.AddDays(1),
                ValidTo = DateTime.UtcNow.AddDays(1).AddHours(4),
                IsRevoked = false,
                CreatedAt = DateTime.UtcNow
            }
        };

        _guestPassRepositoryMock
            .Setup(x => x.GetByDeviceIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(passes);

        // Act
        var result = await _service.GetDeviceGuestPassesAsync(deviceId, CancellationToken.None);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(p => p.PassCode == "123456");
        result.Should().Contain(p => p.PassCode == "789012");
        result.Should().AllSatisfy(p => p.DeviceId.Should().Be(deviceId));
    }

    [Fact]
    public async Task GetDeviceGuestPassesAsync_ShouldReturnEmpty_WhenNoPassesExist()
    {
        // Arrange
        var deviceId = Guid.NewGuid();

        _guestPassRepositoryMock
            .Setup(x => x.GetByDeviceIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<GuestPass>());

        // Act
        var result = await _service.GetDeviceGuestPassesAsync(deviceId, CancellationToken.None);

        // Assert
        result.Should().BeEmpty();
    }
}
