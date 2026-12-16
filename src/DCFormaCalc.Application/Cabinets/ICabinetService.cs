using DCFormaCalc.Application.Common.Models;

namespace DCFormaCalc.Application.Cabinets;

public interface ICabinetService
{
    Task<ServiceResult<IReadOnlyList<CabinetSummaryDto>>> ListCabinetsAsync(Guid kitchenId, CancellationToken cancellationToken = default);
    Task<ServiceResult<CabinetDetailDto>> GetCabinetAsync(Guid cabinetId, CancellationToken cancellationToken = default);
    Task<ServiceResult<CabinetDetailDto>> CreateCabinetAsync(Guid kitchenId, CreateCabinetRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<CabinetDetailDto>> UpdateCabinetAsync(Guid cabinetId, UpdateCabinetRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteCabinetAsync(Guid cabinetId, CancellationToken cancellationToken = default);
    Task<ServiceResult<CabinetDetailDto>> GenerateComponentsAsync(Guid cabinetId, GenerateComponentsRequest request, CancellationToken cancellationToken = default);
}