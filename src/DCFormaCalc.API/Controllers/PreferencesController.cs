using DCFormaCalc.Application.Common.Models;
using DCFormaCalc.Application.Preferences;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DCFormaCalc.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/preferences")]
public sealed class PreferencesController(IUserPreferencesService preferencesService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<UserPreferencesDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        ServiceResult<UserPreferencesDto> result = await preferencesService.GetPreferencesAsync(cancellationToken);

        return result.Succeeded ? Ok(result.Value) : Unauthorized();
    }

    [HttpPut]
    [ProducesResponseType<UserPreferencesDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Update([FromBody] UpdatePreferencesRequest request, CancellationToken cancellationToken)
    {
        ServiceResult<UserPreferencesDto> result = await preferencesService.UpdatePreferencesAsync(request, cancellationToken);

        if (!result.Succeeded)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Failed to update preferences",
                Detail = string.Join(" ", result.Errors),
                Status = StatusCodes.Status400BadRequest
            });
        }

        return Ok(result.Value);
    }

    [HttpGet("defaults")]
    [ProducesResponseType<DefaultPreferencesDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetDefaults(CancellationToken cancellationToken)
    {
        ServiceResult<DefaultPreferencesDto> result = await preferencesService.GetDefaultPreferencesAsync(cancellationToken);

        return result.Succeeded ? Ok(result.Value) : Unauthorized();
    }
}