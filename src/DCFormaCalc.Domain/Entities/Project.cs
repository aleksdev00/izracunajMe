using DCFormaCalc.Domain.Common;

namespace DCFormaCalc.Domain.Entities;

/// <summary>
/// Top-level user-owned design and manufacturing project.
/// </summary>
public sealed class Project : BaseEntity, IOwnedEntity
{
    private Project()
    {
    }

    public Project(Guid ownerUserId, string name, string? description = null)
    {
        if (ownerUserId == Guid.Empty)
        {
            throw new DomainException("Project owner user ID cannot be empty.");
        }

        OwnerUserId = ownerUserId;
        Rename(name);
        UpdateDescription(description);
    }

    public Guid OwnerUserId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public bool IsOwnedBy(Guid userId) => userId != Guid.Empty && OwnerUserId == userId;

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Project name is required.");
        }

        string trimmed = name.Trim();
        if (trimmed.Length > 150)
        {
            throw new DomainException("Project name cannot exceed 150 characters.");
        }

        Name = trimmed;
    }

    public void UpdateDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            Description = null;
            return;
        }

        string trimmed = description.Trim();
        if (trimmed.Length > 1000)
        {
            throw new DomainException("Project description cannot exceed 1000 characters.");
        }

        Description = trimmed;
    }
}
