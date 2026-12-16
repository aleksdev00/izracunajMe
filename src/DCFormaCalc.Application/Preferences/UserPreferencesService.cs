using DCFormaCalc.Application.Common.Interfaces;
using DCFormaCalc.Application.Common.Models;
using DCFormaCalc.Domain.Common;
using DCFormaCalc.Domain.Entities;

namespace DCFormaCalc.Application.Preferences;

/// <summary>
/// Application service managing user preferences with server-side ownership enforcement.
/// </summary>
public sealed class UserPreferencesService(
    ICurrentUserService currentUser,
    IUserPreferencesRepository preferencesRepository) : IUserPreferencesService
{
    public async Task<ServiceResult<UserPreferencesDto>> GetPreferencesAsync(CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null || currentUser.UserId == Guid.Empty)
        {
            return ServiceResult<UserPreferencesDto>.Failure("unauthorized", "User must be authenticated.");
        }

        var userId = currentUser.UserId.Value;
        var preferences = await preferencesRepository.GetByOwnerAsync(userId, cancellationToken);

        if (preferences is null)
        {
            // Return defaults if no preferences exist yet
            var defaults = GetDefaultValues();
            return ServiceResult<UserPreferencesDto>.Success(new UserPreferencesDto(
                Guid.Empty,
                userId,
                defaults,
                DateTimeOffset.UtcNow,
                DateTimeOffset.UtcNow));
        }

        return ServiceResult<UserPreferencesDto>.Success(MapToDto(preferences));
    }

    public async Task<ServiceResult<UserPreferencesDto>> UpdatePreferencesAsync(UpdatePreferencesRequest request, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null || currentUser.UserId == Guid.Empty)
        {
            return ServiceResult<UserPreferencesDto>.Failure("unauthorized", "User must be authenticated.");
        }

        var userId = currentUser.UserId.Value;

        if (request.Values is null || request.Values.Count == 0)
        {
            return ServiceResult<UserPreferencesDto>.Failure("validation_error", "Preferences values cannot be empty.");
        }

        var preferences = await preferencesRepository.GetByOwnerAsync(userId, cancellationToken);

        if (preferences is null)
        {
            preferences = new UserPreferences(userId);
            preferences.SetMany(request.Values);
            await preferencesRepository.AddAsync(preferences, cancellationToken);
        }
        else
        {
            preferences.SetMany(request.Values);
            await preferencesRepository.UpdateAsync(preferences, cancellationToken);
        }

        return ServiceResult<UserPreferencesDto>.Success(MapToDto(preferences));
    }

    public Task<ServiceResult<DefaultPreferencesDto>> GetDefaultPreferencesAsync(CancellationToken cancellationToken = default)
    {
        var defaults = GetDefaultValues();
        return Task.FromResult(ServiceResult<DefaultPreferencesDto>.Success(new DefaultPreferencesDto(defaults)));
    }

    private static UserPreferencesDto MapToDto(UserPreferences preferences)
    {
        return new UserPreferencesDto(
            preferences.Id,
            preferences.OwnerUserId,
            preferences.Values,
            preferences.CreatedAtUtc,
            preferences.UpdatedAtUtc);
    }

    private static Dictionary<string, object?> GetDefaultValues()
    {
        return new Dictionary<string, object?>(PreferenceDefaults.DefaultValues);
    }
}