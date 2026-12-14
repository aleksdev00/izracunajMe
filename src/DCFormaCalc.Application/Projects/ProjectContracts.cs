namespace DCFormaCalc.Application.Projects;

public sealed record CreateProjectRequest(string Name, string? Description = null);

public sealed record ProjectSummaryDto(
    Guid Id,
    string Name,
    string? Description,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);
