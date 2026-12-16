using DCFormaCalc.Application.Kitchens;
using DCFormaCalc.Application.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DCFormaCalc.API.Controllers;

/// <summary>
/// Kitchen management endpoints.
/// </summary>
[ApiController]
[Route("api/v1/projects/{projectId:guid}/kitchens")]
[Authorize]
public sealed class KitchensController(IKitchenService kitchenService) : ControllerBase
{
    /// <summary>
    /// List all kitchens in a project.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ServiceResult<IReadOnlyList<KitchenSummaryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ServiceResult<IReadOnlyList<KitchenSummaryDto>>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ServiceResult<IReadOnlyList<KitchenSummaryDto>>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceResult<IReadOnlyList<KitchenSummaryDto>>>> ListKitchens(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var result = await kitchenService.ListKitchensAsync(projectId, cancellationToken);
        return result.Succeeded ? Ok(result) : HandleFailure(result);
    }

    /// <summary>
    /// Get a specific kitchen with walls and openings.
    /// </summary>
    [HttpGet("{kitchenId:guid}")]
    [ProducesResponseType(typeof(ServiceResult<KitchenDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ServiceResult<KitchenDetailDto>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ServiceResult<KitchenDetailDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceResult<KitchenDetailDto>>> GetKitchen(
        Guid projectId,
        Guid kitchenId,
        CancellationToken cancellationToken = default)
    {
        var result = await kitchenService.GetKitchenAsync(kitchenId, cancellationToken);
        return result.Succeeded ? Ok(result) : HandleFailure(result);
    }

    /// <summary>
    /// Create a new kitchen in a project.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ServiceResult<KitchenDetailDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ServiceResult<KitchenDetailDto>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ServiceResult<KitchenDetailDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceResult<KitchenDetailDto>>> CreateKitchen(
        Guid projectId,
        [FromBody] CreateKitchenRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await kitchenService.CreateKitchenAsync(projectId, request, cancellationToken);
        return result.Succeeded ? CreatedAtAction(nameof(GetKitchen), new { projectId, kitchenId = result.Value!.Id }, result) : HandleFailure(result);
    }

    /// <summary>
    /// Update a kitchen.
    /// </summary>
    [HttpPut("{kitchenId:guid}")]
    [ProducesResponseType(typeof(ServiceResult<KitchenDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ServiceResult<KitchenDetailDto>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ServiceResult<KitchenDetailDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceResult<KitchenDetailDto>>> UpdateKitchen(
        Guid projectId,
        Guid kitchenId,
        [FromBody] UpdateKitchenRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await kitchenService.UpdateKitchenAsync(kitchenId, request, cancellationToken);
        return result.Succeeded ? Ok(result) : HandleFailure(result);
    }

    /// <summary>
    /// Delete a kitchen.
    /// </summary>
    [HttpDelete("{kitchenId:guid}")]
    [ProducesResponseType(typeof(ServiceResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ServiceResult), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ServiceResult), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceResult>> DeleteKitchen(
        Guid projectId,
        Guid kitchenId,
        CancellationToken cancellationToken = default)
    {
        var result = await kitchenService.DeleteKitchenAsync(kitchenId, cancellationToken);
        return result.Succeeded ? Ok(result) : HandleFailure(result);
    }

    /// <summary>
    /// Add an opening (door, window, appliance) to a kitchen wall.
    /// </summary>
    [HttpPost("{kitchenId:guid}/openings")]
    [ProducesResponseType(typeof(ServiceResult<WallOpeningDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ServiceResult<WallOpeningDto>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ServiceResult<WallOpeningDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceResult<WallOpeningDto>>> AddOpening(
        Guid projectId,
        Guid kitchenId,
        [FromBody] AddOpeningRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await kitchenService.AddOpeningAsync(kitchenId, request, cancellationToken);
        return result.Succeeded ? CreatedAtAction(nameof(GetKitchen), new { projectId, kitchenId }, result) : HandleFailure(result);
    }

    /// <summary>
    /// Remove an opening from a kitchen.
    /// </summary>
    [HttpDelete("{kitchenId:guid}/openings/{openingId:guid}")]
    [ProducesResponseType(typeof(ServiceResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ServiceResult), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ServiceResult), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceResult>> RemoveOpening(
        Guid projectId,
        Guid kitchenId,
        Guid openingId,
        CancellationToken cancellationToken = default)
    {
        var result = await kitchenService.RemoveOpeningAsync(kitchenId, openingId, cancellationToken);
        return result.Succeeded ? Ok(result) : HandleFailure(result);
    }

    /// <summary>
    /// Update kitchen walls (for polygonal rooms).
    /// </summary>
    [HttpPut("{kitchenId:guid}/walls")]
    [ProducesResponseType(typeof(ServiceResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ServiceResult), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ServiceResult), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceResult>> UpdateWalls(
        Guid projectId,
        Guid kitchenId,
        [FromBody] UpdateWallsRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await kitchenService.UpdateWallsAsync(kitchenId, request, cancellationToken);
        return result.Succeeded ? Ok(result) : HandleFailure(result);
    }

    private ActionResult<ServiceResult<T>> HandleFailure<T>(ServiceResult<T> result)
    {
        return result.ErrorCode switch
        {
            "unauthorized" => Unauthorized(result),
            "not_found" => NotFound(result),
            "validation_error" => BadRequest(result),
            _ => BadRequest(result)
        };
    }

    private ActionResult<ServiceResult> HandleFailure(ServiceResult result)
    {
        return result.ErrorCode switch
        {
            "unauthorized" => Unauthorized(result),
            "not_found" => NotFound(result),
            "validation_error" => BadRequest(result),
            _ => BadRequest(result)
        };
    }
}