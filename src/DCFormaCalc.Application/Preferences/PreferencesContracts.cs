namespace DCFormaCalc.Application.Preferences;

/// <summary>
/// User preferences DTO for API serialization.
/// </summary>
public sealed record UserPreferencesDto(
    Guid Id,
    Guid OwnerUserId,
    Dictionary<string, object?> Values,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

/// <summary>
/// Request to update user preferences.
/// </summary>
public sealed record UpdatePreferencesRequest(Dictionary<string, object?> Values);

/// <summary>
/// Default preferences returned for new users.
/// </summary>
public sealed record DefaultPreferencesDto(Dictionary<string, object?> Values);