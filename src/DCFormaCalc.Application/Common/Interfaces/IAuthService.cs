using DCFormaCalc.Application.Auth;
using DCFormaCalc.Application.Common.Models;

namespace DCFormaCalc.Application.Common.Interfaces;

/// <summary>
/// Handles account registration, authentication token issuance, and user profile lookup.
/// </summary>
public interface IAuthService
{
    Task<ServiceResult<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);

    Task<ServiceResult<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);

    Task<UserProfileDto?> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default);
}
