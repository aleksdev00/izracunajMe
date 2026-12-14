using DCFormaCalc.Application.Auth;
using DCFormaCalc.Application.Common.Interfaces;
using DCFormaCalc.Application.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DCFormaCalc.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(
    IAuthService authService,
    ICurrentUserService currentUserService) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        ServiceResult<AuthResponse> result = await authService.RegisterAsync(request, cancellationToken);
        if (!result.Succeeded || result.Value is null)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Registration failed",
                Detail = string.Join(" ", result.Errors),
                Status = StatusCodes.Status400BadRequest
            });
        }

        return CreatedAtAction(nameof(GetMe), result.Value);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        ServiceResult<AuthResponse> result = await authService.LoginAsync(request, cancellationToken);
        if (!result.Succeeded || result.Value is null)
        {
            int statusCode = result.ErrorCode == "account_locked"
                ? StatusCodes.Status423Locked
                : StatusCodes.Status401Unauthorized;

            return StatusCode(statusCode, new ProblemDetails
            {
                Title = "Authentication failed",
                Detail = string.Join(" ", result.Errors),
                Status = statusCode
            });
        }

        return Ok(result.Value);
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<UserProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        if (!currentUserService.IsAuthenticated || currentUserService.UserId is null)
        {
            return Unauthorized();
        }

        UserProfileDto? profile = await authService.GetProfileAsync(currentUserService.UserId.Value, cancellationToken);
        return profile is null ? Unauthorized() : Ok(profile);
    }
}
