using DCFormaCalc.Application.Common.Models;

namespace DCFormaCalc.Application.Blueprints;

public interface IBlueprintService
{
    Task<ServiceResult<BlueprintDto>> GenerateAsync(Guid kitchenId, GenerateBlueprintRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<string>> GenerateSvgAsync(Guid kitchenId, CancellationToken cancellationToken = default);
    Task<ServiceResult<string>> GenerateThreeJsSceneAsync(Guid kitchenId, CancellationToken cancellationToken = default);
}