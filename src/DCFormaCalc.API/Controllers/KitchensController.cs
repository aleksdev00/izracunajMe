using DCFormaCalc.Application.Common.Models;
using DCFormaCalc.Application.Kitchens;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DCFormaCalc.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/projects/{projectId:guid}/kitchens")]
public sealed class KitchensController(IKitchenService kitchenService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<KitchenSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> List(Guid projectId, CancellationToken cancellationToken)
    {
        ServiceResult<IReadOnlyList<KitchenSummaryDto>> result = await kitchenService.ListKitchensAsync(projectId, cancellationToken);

        if (!result.Succeeded && result.ErrorCode == "not_found")
        {
            return NotFound();
        }

        return result.Succeeded ? Ok(result.Value) : Unauthorized();
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<KitchenDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid projectId, Guid id, CancellationToken cancellationToken)
    {
        ServiceResult<KitchenDetailDto> result = await kitchenService.GetKitchenAsync(id, cancellationToken);

        if (!result.Succeeded && result.ErrorCode == "not_found")
        {
            return NotFound();
        }

        return result.Succeeded ? Ok(result.Value) : Unauthorized();
    }

    [HttpPost]
    [ProducesResponseType<KitchenDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create(Guid projectId, [FromBody] CreateKitchenRequest request, CancellationToken cancellationToken)
    {
        ServiceResult<KitchenDetailDto> result = await kitchenService.CreateKitchenAsync(projectId, request, cancellationToken);

        if (!result.Succeeded)
        {
            var statusCode = result.ErrorCode switch
            {
                "not_found" => StatusCodes.Status404NotFound,
                "validation_error" => StatusCodes.Status400BadRequest,
                _ => StatusCodes.Status401Unauthorized
            };

            return Problem(
                title: "Failed to create kitchen",
                detail: string.Join(" ", result.Errors),
                statusCode: statusCode);
        }

        return CreatedAtAction(nameof(GetById), new { projectId, id = result.Value!.Id }, result.Value);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<KitchenDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid projectId, Guid id, [FromBody] UpdateKitchenRequest request, CancellationToken cancellationToken)
    {
        ServiceResult<KitchenDetailDto> result = await kitchenService.UpdateKitchenAsync(id, request, cancellationToken);

        if (!result.Succeeded)
        {
            var statusCode = result.ErrorCode switch
            {
                "not_found" => StatusCodes.Status404NotFound,
                "validation_error" => StatusCodes.Status400BadRequest,
                _ => StatusCodes.Status401Unauthorized
            };

            return Problem(
                title: "Failed to update kitchen",
                detail: string.Join(" ", result.Errors),
                statusCode: statusCode);
        }

        return Ok(result.Value);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid projectId, Guid id, CancellationToken cancellationToken)
    {
        ServiceResult result = await kitchenService.DeleteKitchenAsync(id, cancellationToken);

        if (!result.Succeeded)
        {
            var statusCode = result.ErrorCode switch
            {
                "not_found" => StatusCodes.Status404NotFound,
                _ => StatusCodes.Status401Unauthorized
            };

            return Problem(
                title: "Failed to delete kitchen",
                detail: string.Join(" ", result.Errors),
                statusCode: statusCode);
        }

        return NoContent();
    }

    [HttpPost("{id:guid}/openings")]
    [ProducesResponseType<WallOpeningDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddOpening(Guid projectId, Guid id, [FromBody] AddOpeningRequest request, CancellationToken cancellationToken)
    {
        ServiceResult<WallOpeningDto> result = await kitchenService.AddOpeningAsync(id, request, cancellationToken);

        if (!result.Succeeded)
        {
            var statusCode = result.ErrorCode switch
            {
                "not_found" => StatusCodes.Status404NotFound,
                "validation_error" => StatusCodes.Status400BadRequest,
                _ => StatusCodes.Status401Unauthorized
            };

            return Problem(
                title: "Failed to add opening",
                detail: string.Join(" ", result.Errors),
                statusCode: statusCode);
        }

        return CreatedAtAction(nameof(GetById), new { projectId, id }, result.Value);
    }

    [HttpDelete("{id:guid}/openings/{openingId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveOpening(Guid projectId, Guid id, Guid openingId, CancellationToken cancellationToken)
    {
        ServiceResult result = await kitchenService.RemoveOpeningAsync(id, openingId, cancellationToken);

        if (!result.Succeeded)
        {
            var statusCode = result.ErrorCode switch
            {
                "not_found" => StatusCodes.Status404NotFound,
                _ => StatusCodes.Status401Unauthorized
            };

            return Problem(
                title: "Failed to remove opening",
                detail: string.Join(" ", result.Errors),
                statusCode: statusCode);
        }

        return NoContent();
    }

    [HttpPut("{id:guid}/walls")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateWalls(Guid projectId, Guid id, [FromBody] UpdateWallsRequest request, CancellationToken cancellationToken)
    {
        ServiceResult result = await kitchenService.UpdateWallsAsync(id, request, cancellationToken);

        if (!result.Succeeded)
        {
            var statusCode = result.ErrorCode switch
            {
                "not_found" => StatusCodes.Status404NotFound,
                _ => StatusCodes.Status401Unauthorized
            };

            return Problem(
                title: "Failed to update walls",
                detail: string.Join(" ", result.Errors),
                statusCode: statusCode);
        }

        return NoContent();
    }
}