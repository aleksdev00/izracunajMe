using DCFormaCalc.Application.Common.Interfaces;
using DCFormaCalc.Application.Common.Models;
using DCFormaCalc.Domain.Common;
using DCFormaCalc.Domain.Entities;

namespace DCFormaCalc.Application.Projects;

public interface IProjectService
{
    Task<ServiceResult<IReadOnlyList<ProjectSummaryDto>>> ListOwnedProjectsAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult<ProjectSummaryDto>> GetOwnedProjectAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<ServiceResult<ProjectSummaryDto>> CreateProjectAsync(CreateProjectRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// Application service managing projects with strict server-side account ownership enforcement.
/// </summary>
public sealed class ProjectService(
    ICurrentUserService currentUser,
    IProjectRepository projectRepository) : IProjectService
{
    public async Task<ServiceResult<IReadOnlyList<ProjectSummaryDto>>> ListOwnedProjectsAsync(CancellationToken cancellationToken = default)
    {
        if (!TryGetAuthenticatedUserId(out Guid userId))
        {
            return ServiceResult<IReadOnlyList<ProjectSummaryDto>>.Failure("unauthorized", "Authenticated user context is required.");
        }

        IReadOnlyList<Project> projects = await projectRepository.ListByOwnerAsync(userId, cancellationToken);
        IReadOnlyList<ProjectSummaryDto> result = projects.Select(MapToDto).ToList();
        return ServiceResult<IReadOnlyList<ProjectSummaryDto>>.Success(result);
    }

    public async Task<ServiceResult<ProjectSummaryDto>> GetOwnedProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        if (!TryGetAuthenticatedUserId(out Guid userId))
        {
            return ServiceResult<ProjectSummaryDto>.Failure("unauthorized", "Authenticated user context is required.");
        }

        if (projectId == Guid.Empty)
        {
            return ServiceResult<ProjectSummaryDto>.Failure("validation_error", "Project identifier cannot be empty.");
        }

        Project? project = await projectRepository.GetByIdForOwnerAsync(projectId, userId, cancellationToken);
        if (project is null || !project.IsOwnedBy(userId))
        {
            return ServiceResult<ProjectSummaryDto>.Failure("not_found", "Project was not found.");
        }

        return ServiceResult<ProjectSummaryDto>.Success(MapToDto(project));
    }

    public async Task<ServiceResult<ProjectSummaryDto>> CreateProjectAsync(CreateProjectRequest request, CancellationToken cancellationToken = default)
    {
        if (!TryGetAuthenticatedUserId(out Guid userId))
        {
            return ServiceResult<ProjectSummaryDto>.Failure("unauthorized", "Authenticated user context is required.");
        }

        try
        {
            var project = new Project(userId, request.Name, request.Description);
            await projectRepository.AddAsync(project, cancellationToken);
            await projectRepository.SaveChangesAsync(cancellationToken);
            return ServiceResult<ProjectSummaryDto>.Success(MapToDto(project));
        }
        catch (DomainException ex)
        {
            return ServiceResult<ProjectSummaryDto>.Failure("validation_error", ex.Message);
        }
    }

    private bool TryGetAuthenticatedUserId(out Guid userId)
    {
        if (currentUser.IsAuthenticated && currentUser.UserId is Guid id && id != Guid.Empty)
        {
            userId = id;
            return true;
        }

        userId = Guid.Empty;
        return false;
    }

    private static ProjectSummaryDto MapToDto(Project project) =>
        new(project.Id, project.Name, project.Description, project.CreatedAtUtc, project.UpdatedAtUtc);
}
