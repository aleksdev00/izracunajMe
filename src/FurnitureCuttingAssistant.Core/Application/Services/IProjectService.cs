using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Application.Models;

namespace FurnitureCuttingAssistant.Core.Application.Services;

public interface IProjectService
{
    Task<IReadOnlyList<Project>> GetProjectsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProjectSummary>> GetProjectSummariesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProjectSummary>> GetProjectSummariesAsync(bool isArchived, string? search, CancellationToken cancellationToken = default);
    Task<ProjectSummary?> GetProjectSummaryAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Project?> GetProjectAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApplicationResult<Project>> CreateProjectAsync(Project project, CancellationToken cancellationToken = default);
    Task<ApplicationResult<Project>> UpdateProjectAsync(Guid id, Project project, CancellationToken cancellationToken = default);
    Task<ApplicationResult<Project>> SetArchivedAsync(Guid id, bool isArchived, CancellationToken cancellationToken = default);
    Task<ApplicationResult<bool>> DeleteProjectAsync(Guid id, CancellationToken cancellationToken = default);
}
