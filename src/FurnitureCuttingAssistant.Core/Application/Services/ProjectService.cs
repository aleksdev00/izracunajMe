using FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;
using FurnitureCuttingAssistant.Core.Application.Models;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Validation;

namespace FurnitureCuttingAssistant.Core.Application.Services;

public sealed class ProjectService(IProjectRepository repository, IFurnitureElementRepository elements) : IProjectService
{
    public Task<IReadOnlyList<Project>> GetProjectsAsync(CancellationToken ct = default) => repository.GetAllAsync(ct);
    public Task<Project?> GetProjectAsync(Guid id, CancellationToken ct = default) => repository.GetByIdAsync(id, ct);

    public async Task<IReadOnlyList<ProjectSummary>> GetProjectSummariesAsync(CancellationToken ct = default)
        => await GetProjectSummariesAsync(false, null, ct);

    public async Task<IReadOnlyList<ProjectSummary>> GetProjectSummariesAsync(bool isArchived, string? search, CancellationToken ct = default)
    {
        var projects = await repository.SearchAsync(isArchived, search, ct);
        var summaries = new List<ProjectSummary>(projects.Count);
        foreach (var project in projects)
            summaries.Add(new(project, (await elements.GetByProjectIdAsync(project.Id, ct)).Count));
        return summaries;
    }

    public async Task<ProjectSummary?> GetProjectSummaryAsync(Guid id, CancellationToken ct = default)
    {
        var project = await repository.GetByIdAsync(id, ct);
        return project is null ? null : new(project, (await elements.GetByProjectIdAsync(id, ct)).Count);
    }

    public async Task<ApplicationResult<Project>> CreateProjectAsync(Project project, CancellationToken ct = default)
    {
        var validation = ProjectValidator.Validate(project);
        if (!validation.IsValid) return ApplicationResult<Project>.ValidationFailure(validation);
        if (project.Id == Guid.Empty) project.Id = Guid.NewGuid();
        project.Note = NormalizeNote(project.Note);
        var now = DateTimeOffset.UtcNow;
        project.CreatedAt = project.UpdatedAt = now;
        await repository.AddAsync(project, ct);
        return ApplicationResult<Project>.Success(project);
    }

    public async Task<ApplicationResult<Project>> UpdateProjectAsync(Guid id, Project project, CancellationToken ct = default)
    {
        var validation = ProjectValidator.Validate(project);
        if (!validation.IsValid) return ApplicationResult<Project>.ValidationFailure(validation);
        var existing = await repository.GetByIdAsync(id, ct);
        if (existing is null) return ApplicationResult<Project>.NotFound();
        project.Note = NormalizeNote(project.Note);
        project.Id = id; project.CreatedAt = existing.CreatedAt; project.UpdatedAt = DateTimeOffset.UtcNow; project.IsArchived = existing.IsArchived;
        await repository.UpdateAsync(project, ct);
        return ApplicationResult<Project>.Success(project);
    }

    public async Task<ApplicationResult<Project>> SetArchivedAsync(Guid id, bool isArchived, CancellationToken ct = default)
    {
        var existing = await repository.GetByIdAsync(id, ct);
        if (existing is null) return ApplicationResult<Project>.NotFound();
        await repository.SetArchivedAsync(id, isArchived, ct);
        existing.IsArchived = isArchived;
        return ApplicationResult<Project>.Success(existing);
    }

    public async Task<ApplicationResult<bool>> DeleteProjectAsync(Guid id, CancellationToken ct = default)
    {
        if (await repository.GetByIdAsync(id, ct) is null) return ApplicationResult<bool>.NotFound();
        await repository.DeleteAsync(id, ct);
        return ApplicationResult<bool>.Success(true);
    }

    private static string? NormalizeNote(string? note) => string.IsNullOrWhiteSpace(note) ? null : note.Trim();
}
