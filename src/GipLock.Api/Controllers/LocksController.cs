using System.Security.Claims;
using GipLock.Application.DTOs;
using GipLock.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GipLock.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class LocksController : ControllerBase
{
    private readonly DeviceManagementService _deviceService;
    private readonly GuestPassService _guestPassService;

    public LocksController(DeviceManagementService deviceService, GuestPassService guestPassService)
    {
        _deviceService = deviceService;
        _guestPassService = guestPassService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<DeviceDto>>> GetLocks(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var devices = await _deviceService.GetUserDevicesAsync(userId, cancellationToken);
        return Ok(devices);
    }

    [HttpGet("{id}/status")]
    public async Task<ActionResult<LockStatusDto>> GetLockStatus(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var status = await _deviceService.GetDeviceStatusAsync(id, cancellationToken);
            return Ok(status);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost("{id}/unlock")]
    public async Task<ActionResult> UnlockDevice(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();

        try
        {
            var success = await _deviceService.UnlockDeviceAsync(id, userId, cancellationToken);
            return success ? Ok(new { message = "Device unlocked successfully" })
                          : StatusCode(500, new { message = "Failed to unlock device" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id}/guest-pass")]
    public async Task<ActionResult<GuestPassDto>> CreateGuestPass(Guid id, [FromBody] CreateGuestPassRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var guestPass = await _guestPassService.CreateGuestPassAsync(request, cancellationToken);
            return Created($"/api/v1/locks/{id}/guest-passes/{guestPass.Id}", guestPass);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpGet("{id}/logs")]
    public async Task<ActionResult<IEnumerable<AccessLogDto>>> GetLogs(Guid id, CancellationToken cancellationToken, [FromQuery] int skip = 0, [FromQuery] int take = 50)
    {
        var logs = await _deviceService.GetAccessLogsAsync(id, skip, take, cancellationToken);
        return Ok(logs);
    }

    private Guid GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.Parse(userIdClaim ?? throw new UnauthorizedAccessException());
    }
}
