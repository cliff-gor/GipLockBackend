using GipLock.Application.DTOs;
using GipLock.Infrastructure.Security;
using Microsoft.AspNetCore.Mvc;

namespace GipLock.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var response = await _authService.AuthenticateAsync(request, cancellationToken);
        if (response == null)
        {
            return Unauthorized(new { message = "Invalid email or password" });
        }

        return Ok(response);
    }

    [HttpPost("register")]
    public async Task<ActionResult<UserDto>> Register([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await _authService.RegisterAsync(request.Email, request.Password, cancellationToken);
        if (user == null)
        {
            return BadRequest(new { message = "User already exists" });
        }

        return Created($"/api/v1/users/{user.Id}", user);
    }
}
