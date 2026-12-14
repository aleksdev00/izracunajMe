using DCFormaCalc.Domain.Common;

namespace DCFormaCalc.Domain.Entities;

/// <summary>
/// Kitchen space boundary within a project. Detailed room layout properties will be added in Phase 1+.
/// </summary>
public sealed class Kitchen : BaseEntity, IOwnedEntity
{
    private Kitchen()
    {
    }

    public Kitchen(Guid ownerUserId, Guid projectId, string name)
    {
        if (ownerUserId == Guid.Empty)
        {
            throw new DomainException("Owner user ID cannot be empty.");
        }

        if (projectId == Guid.Empty)
        {
            throw new DomainException("Project ID cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Kitchen name is required.");
        }

        OwnerUserId = ownerUserId;
        ProjectId = projectId;
        Name = name.Trim();
    }

    public Guid OwnerUserId { get; private set; }

    public Guid ProjectId { get; private set; }

    public string Name { get; private set; } = string.Empty;
}
