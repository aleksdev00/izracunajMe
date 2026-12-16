using DCFormaCalc.Application.Common.Models;

namespace DCFormaCalc.Application.Kitchens;

public interface IKitchenService
{
    Task<ServiceResult<IReadOnlyList<KitchenSummaryDto>>> ListKitchensAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<ServiceResult<KitchenDetailDto>> GetKitchenAsync(Guid kitchenId, CancellationToken cancellationToken = default);

    Task<ServiceResult<KitchenDetailDto>> CreateKitchenAsync(Guid projectId, CreateKitchenRequest request, CancellationToken cancellationToken = default);

    Task<ServiceResult<KitchenDetailDto>> UpdateKitchenAsync(Guid kitchenId, UpdateKitchenRequest request, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteKitchenAsync(Guid kitchenId, CancellationToken cancellationToken = default);

    Task<ServiceResult<WallOpeningDto>> AddOpeningAsync(Guid kitchenId, AddOpeningRequest request, CancellationToken cancellationToken = default);

    Task<ServiceResult> RemoveOpeningAsync(Guid kitchenId, Guid openingId, CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateWallsAsync(Guid kitchenId, UpdateWallsRequest request, CancellationToken cancellationToken = default);
}