using DCFormaCalc.Application.Common.Interfaces;
using DCFormaCalc.Application.Common.Models;
using DCFormaCalc.Application.Projects;
using DCFormaCalc.Domain.Entities;

namespace DCFormaCalc.Application.Tests;

public sealed class ProjectServiceTests
{
    [Fact]
    public async Task CreateProjectAsync_WhenUnauthenticated_ReturnsUnauthorized()
    {
        var currentUser = new FakeCurrentUserService(null, false);
        var repository = new InMemoryProjectRepository();
        var service = new ProjectService(currentUser, repository);

        ServiceResult<ProjectSummaryDto> result = await service.CreateProjectAsync(
            new CreateProjectRequest("Kitchen A"));

        Assert.False(result.Succeeded);
        Assert.Equal("unauthorized", result.ErrorCode);
        Assert.Empty(repository.Items);
    }

    [Fact]
    public async Task CreateProjectAsync_WhenAuthenticated_BindsOwnerFromCurrentUser()
    {
        var userId = Guid.NewGuid();
        var currentUser = new FakeCurrentUserService(userId, true);
        var repository = new InMemoryProjectRepository();
        var service = new ProjectService(currentUser, repository);

        ServiceResult<ProjectSummaryDto> result = await service.CreateProjectAsync(
            new CreateProjectRequest("Oak Kitchen", "Phase 0 test"));

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Value);
        Assert.Equal("Oak Kitchen", result.Value.Name);
        Assert.Single(repository.Items);
        Assert.Equal(userId, repository.Items[0].OwnerUserId);
    }

    [Fact]
    public async Task GetOwnedProjectAsync_WhenRequestedByDifferentUser_ReturnsNotFound()
    {
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();
        var repository = new InMemoryProjectRepository();
        var userAProject = new Project(userA, "Private Kitchen");
        await repository.AddAsync(userAProject);

        var serviceForUserB = new ProjectService(new FakeCurrentUserService(userB, true), repository);

        ServiceResult<ProjectSummaryDto> result = await serviceForUserB.GetOwnedProjectAsync(userAProject.Id);

        Assert.False(result.Succeeded);
        Assert.Equal("not_found", result.ErrorCode);
    }

    [Fact]
    public async Task ListOwnedProjectsAsync_ReturnsOnlyAuthenticatedUsersProjects()
    {
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();
        var repository = new InMemoryProjectRepository();
        await repository.AddAsync(new Project(userA, "User A Kitchen 1"));
        await repository.AddAsync(new Project(userA, "User A Kitchen 2"));
        await repository.AddAsync(new Project(userB, "User B Kitchen 1"));

        var serviceForUserA = new ProjectService(new FakeCurrentUserService(userA, true), repository);

        ServiceResult<IReadOnlyList<ProjectSummaryDto>> result = await serviceForUserA.ListOwnedProjectsAsync();

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Value);
        Assert.Equal(2, result.Value.Count);
        Assert.All(result.Value, p => Assert.StartsWith("User A", p.Name));
    }

    private sealed class FakeCurrentUserService(Guid? userId, bool isAuthenticated) : ICurrentUserService
    {
        public Guid? UserId { get; } = userId;

        public string? Email => IsAuthenticated ? "user@example.com" : null;

        public bool IsAuthenticated { get; } = isAuthenticated;
    }

    private sealed class InMemoryProjectRepository : IProjectRepository
    {
        public List<Project> Items { get; } = [];

        public Task<IReadOnlyList<Project>> ListByOwnerAsync(Guid ownerUserId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Project> owned = Items.Where(p => p.OwnerUserId == ownerUserId).ToList();
            return Task.FromResult(owned);
        }

        public Task<Project?> GetByIdForOwnerAsync(Guid id, Guid ownerUserId, CancellationToken cancellationToken = default)
        {
            Project? match = Items.FirstOrDefault(p => p.Id == id && p.OwnerUserId == ownerUserId);
            return Task.FromResult(match);
        }

        public Task AddAsync(Project project, CancellationToken cancellationToken = default)
        {
            Items.Add(project);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
