using DCFormaCalc.Application.Common.Models;
using DCFormaCalc.Application.Projects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DCFormaCalc.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/projects")]
public sealed class ProjectsController(IProjectService projectService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ProjectSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        ServiceResult<IReadOnlyList<ProjectSummaryDto>> result =
            await projectService.ListOwnedProjectsAsync(cancellationToken);

        return result.Succeeded ? Ok(result.Value) : Unauthorized();
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ProjectSummaryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        ServiceResult<ProjectSummaryDto> result =
            await projectService.GetOwnedProjectAsync(id, cancellationToken);

        if (result.Succeeded)
        {
            return Ok(result.Value);
        }

        return result.ErrorCode switch
        {
            "unauthorized" => Unauthorized(),
            "validation_error" => BadRequest(new ProblemDetails
            {
                Title = "Invalid request",
                Detail = string.Join(" ", result.Errors),
                Status = StatusCodes.Status400BadRequest
            }),
            _ => NotFound()
        };
    }

    [HttpPost]
    [ProducesResponseType<ProjectSummaryDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateProjectRequest request, CancellationToken cancellationToken)
    {
        ServiceResult<ProjectSummaryDto> result =
            await projectService.CreateProjectAsync(request, cancellationToken);

        if (!result.Succeeded || result.Value is null)
        {
            return result.ErrorCode == "unauthorized"
                ? Unauthorized()
                : BadRequest(new ProblemDetails
                {
                    Title = "Project creation failed",
                    Detail = string.Join(" ", result.Errors),
                    Status = StatusCodes.Status400BadRequest
                });
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value);
    }
}
