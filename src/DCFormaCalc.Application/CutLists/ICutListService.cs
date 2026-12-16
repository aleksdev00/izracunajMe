using DCFormaCalc.Application.Common.Models;

namespace DCFormaCalc.Application.CutLists;

public interface ICutListService
{
    Task<ServiceResult<CutListDto>> GenerateAsync(Guid kitchenId, GenerateCutListRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<ExportResultDto>> ExportAsync(Guid kitchenId, ExportCutListRequest request, CancellationToken cancellationToken = default);
}