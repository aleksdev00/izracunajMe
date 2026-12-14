using DCFormaCalc.Application.Auth;
using DCFormaCalc.Application.Common.Interfaces;
using DCFormaCalc.Application.Common.Models;
using Microsoft.AspNetCore.Identity;

namespace DCFormaCalc.Infrastructure.Identity;

/// <summary>
/// ASP.NET Core Identity implementation of user registration, login, and profile retrieval.
/// </summary>
public sealed class IdentityAuthService(
    UserManager<ApplicationUser> userManager,
    JwtTokenService jwtTokenService,
    TimeProvider timeProvider) : IAuthService
{
    public async Task<ServiceResult<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password) ||
            string.IsNullOrWhiteSpace(request.DisplayName))
        {
            return ServiceResult<AuthResponse>.Failure("validation_error", "Email, password, and display name are required.");
        }

        string email = request.Email.Trim();
        string displayName = request.DisplayName.Trim();

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            DisplayName = displayName,
            CreatedAtUtc = timeProvider.GetUtcNow()
        };

        IdentityResult createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            string[] errors = createResult.Errors.Select(e => e.Description).ToArray();
            return ServiceResult<AuthResponse>.Failure("registration_failed", errors);
        }

        return CreateTokenResponse(user);
    }

    public async Task<ServiceResult<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return ServiceResult<AuthResponse>.Failure("validation_error", "Email and password are required.");
        }

        string email = request.Email.Trim();
        ApplicationUser? user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            return ServiceResult<AuthResponse>.Failure("invalid_credentials", "Invalid email or password.");
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            return ServiceResult<AuthResponse>.Failure("account_locked", "This account is temporarily locked.");
        }

        bool validPassword = await userManager.CheckPasswordAsync(user, request.Password);
        if (!validPassword)
        {
            await userManager.AccessFailedAsync(user);
            return ServiceResult<AuthResponse>.Failure("invalid_credentials", "Invalid email or password.");
        }

        await userManager.ResetAccessFailedCountAsync(user);
        return CreateTokenResponse(user);
    }

    public async Task<UserProfileDto?> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            return null;
        }

        ApplicationUser? user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return null;
        }

        return new UserProfileDto(user.Id, user.Email ?? string.Empty, user.DisplayName);
    }

    private ServiceResult<AuthResponse> CreateTokenResponse(ApplicationUser user)
    {
        (string token, DateTimeOffset expiresAt) = jwtTokenService.GenerateAccessToken(user);
        var profile = new UserProfileDto(user.Id, user.Email ?? string.Empty, user.DisplayName);
        return ServiceResult<AuthResponse>.Success(new AuthResponse(token, expiresAt, profile));
    }
}
