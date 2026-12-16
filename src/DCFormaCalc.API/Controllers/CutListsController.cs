using DCFormaCalc.Application.CutLists;
using DCFormaCalc.Application.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DCFormaCalc.API.Controllers;

/// <summary>
/// Cut list generation and export endpoints.
/// </summary>
[ApiController]
[Route("api/v1/kitchens/{kitchenId:guid}/cutlist")]
[Authorize]
public sealed class CutListsController(ICutListService cutListService) : ControllerBase
{
    /// <summary>
    /// Generate optimized cut list for a kitchen.
    /// </summary>
    [HttpPost("generate")]
    [ProducesResponseType(typeof(ServiceResult<CutListDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ServiceResult<CutListDto>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ServiceResult<CutListDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceResult<CutListDto>>> GenerateCutList(
        Guid kitchenId,
        [FromBody] GenerateCutListRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await cutListService.GenerateAsync(kitchenId, request, cancellationToken);
        return result.Succeeded ? Ok(result) : HandleFailure(result);
    }

    /// <summary>
    /// Export cut list in various formats (CSV, JSON, DXF, PDF/HTML).
    /// </summary>
    [HttpPost("export")]
    [ProducesResponseType(typeof(ServiceResult<ExportResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ServiceResult<ExportResultDto>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ServiceResult<ExportResultDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceResult<ExportResultDto>>> ExportCutList(
        Guid kitchenId,
        [FromBody] ExportCutListRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await cutListService.ExportAsync(kitchenId, request, cancellationToken);
        return result.Succeeded ? Ok(result) : HandleFailure(result);
    }

    private ActionResult<ServiceResult<T>> HandleFailure<T>(ServiceResult<T> result)
    {
        return result.ErrorCode switch
        {
            "unauthorized" => Unauthorized(result),
            "not_found" => NotFound(result),
            _ => BadRequest(result)
        };
    }
}