using DCFormaCalc.Application.Cabinets;
using DCFormaCalc.Application.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DCFormaCalc.API.Controllers;

[ApiController]
[Route("api/v1/kitchens/{kitchenId:guid}/cabinets")]
[Authorize]
public sealed class CabinetsController(ICabinetService cabinetService) : ControllerBase
{
    /// <summary>
    /// List all cabinets in a kitchen.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<ServiceResult<IReadOnlyList<CabinetSummaryDto>>>> ListCabinets(
        Guid kitchenId,
        CancellationToken cancellationToken = default)
    {
        var result = await cabinetService.ListCabinetsAsync(kitchenId, cancellationToken);
        return result.Succeeded ? Ok(result) : NotFound(result);
    }

    /// <summary>
    /// Get a specific cabinet with its components.
    /// </summary>
    [HttpGet("{cabinetId:guid}")]
    public async Task<ActionResult<ServiceResult<CabinetDetailDto>>> GetCabinet(
        Guid kitchenId,
        Guid cabinetId,
        CancellationToken cancellationToken = default)
    {
        var result = await cabinetService.GetCabinetAsync(cabinetId, cancellationToken);
        return result.Succeeded ? Ok(result) : NotFound(result);
    }

    /// <summary>
    /// Create a new cabinet in a kitchen.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<ServiceResult<CabinetDetailDto>>> CreateCabinet(
        Guid kitchenId,
        [FromBody] CreateCabinetRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await cabinetService.CreateCabinetAsync(kitchenId, request, cancellationToken);
        return result.Succeeded ? CreatedAtAction(nameof(GetCabinet), new { kitchenId, cabinetId = result.Value!.Id }, result) : BadRequest(result);
    }

    /// <summary>
    /// Update a cabinet.
    /// </summary>
    [HttpPut("{cabinetId:guid}")]
    public async Task<ActionResult<ServiceResult<CabinetDetailDto>>> UpdateCabinet(
        Guid kitchenId,
        Guid cabinetId,
        [FromBody] UpdateCabinetRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await cabinetService.UpdateCabinetAsync(cabinetId, request, cancellationToken);
        return result.Succeeded ? Ok(result) : NotFound(result);
    }

    /// <summary>
    /// Delete a cabinet.
    /// </summary>
    [HttpDelete("{cabinetId:guid}")]
    public async Task<ActionResult<ServiceResult>> DeleteCabinet(
        Guid kitchenId,
        Guid cabinetId,
        CancellationToken cancellationToken = default)
    {
        var result = await cabinetService.DeleteCabinetAsync(cabinetId, cancellationToken);
        return result.Succeeded ? Ok(result) : NotFound(result);
    }

    /// <summary>
    /// Regenerate cabinet components using a specific construction rule set.
    /// </summary>
    [HttpPost("{cabinetId:guid}/generate-components")]
    public async Task<ActionResult<ServiceResult<CabinetDetailDto>>> GenerateComponents(
        Guid kitchenId,
        Guid cabinetId,
        [FromBody] GenerateComponentsRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await cabinetService.GenerateComponentsAsync(cabinetId, request, cancellationToken);
        return result.Succeeded ? Ok(result) : NotFound(result);
    }
}