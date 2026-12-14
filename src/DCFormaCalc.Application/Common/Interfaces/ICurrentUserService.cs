namespace DCFormaCalc.Application.Common.Interfaces;

/// <summary>
/// Provides the authenticated user context resolved from the current HTTP/API request.
/// </summary>
public interface ICurrentUserService
{
    Guid? UserId { get; }

    string? Email { get; }

    bool IsAuthenticated { get; }
}
