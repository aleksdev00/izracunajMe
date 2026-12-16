using DCFormaCalc.Application.Common.Models;

namespace DCFormaCalc.Application.Preferences;

public interface IUserPreferencesService
{
    Task<ServiceResult<UserPreferencesDto>> GetPreferencesAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<UserPreferencesDto>> UpdatePreferencesAsync(UpdatePreferencesRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<DefaultPreferencesDto>> GetDefaultPreferencesAsync(CancellationToken cancellationToken = default);
}