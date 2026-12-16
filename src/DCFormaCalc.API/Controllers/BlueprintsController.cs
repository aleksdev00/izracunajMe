using DCFormaCalc.Application.Blueprints;
using DCFormaCalc.Application.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DCFormaCalc.API.Controllers;

/// <summary>
/// Blueprint generation endpoints for 2D SVG and 3D Three.js scenes.
/// </summary>
[ApiController]
[Route("api/v1/kitchens/{kitchenId:guid}/blueprint")]
[Authorize]
public sealed class BlueprintsController(IBlueprintService blueprintService) : ControllerBase
{
    /// <summary>
    /// Generate 2D blueprint data with dimensions.
    /// </summary>
    [HttpPost("generate")]
    [ProducesResponseType(typeof(ServiceResult<BlueprintDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ServiceResult<BlueprintDto>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ServiceResult<BlueprintDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceResult<BlueprintDto>>> GenerateBlueprint(
        Guid kitchenId,
        [FromBody] GenerateBlueprintRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await blueprintService.GenerateAsync(kitchenId, request, cancellationToken);
        return result.Succeeded ? Ok(result) : HandleFailure(result);
    }

    /// <summary>
    /// Generate 2D blueprint as SVG for display/printing.
    /// </summary>
    [HttpGet("svg")]
    [ProducesResponseType(typeof(ServiceResult<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ServiceResult<string>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ServiceResult<string>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceResult<string>>> GetSvg(
        Guid kitchenId,
        CancellationToken cancellationToken = default)
    {
        var result = await blueprintService.GenerateSvgAsync(kitchenId, cancellationToken);
        return result.Succeeded ? Ok(result) : HandleFailure(result);
    }

    /// <summary>
    /// Generate 3D scene as Three.js JSON for HybridWebView.
    /// </summary>
    [HttpGet("threejs")]
    [ProducesResponseType(typeof(ServiceResult<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ServiceResult<string>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ServiceResult<string>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceResult<string>>> GetThreeJsScene(
        Guid kitchenId,
        CancellationToken cancellationToken = default)
    {
        var result = await blueprintService.GenerateThreeJsSceneAsync(kitchenId, cancellationToken);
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