using DCFormaCalc.Domain.Common;

namespace DCFormaCalc.Domain.Entities;

/// <summary>
/// User-scoped material definition boundary for cabinet construction.
/// </summary>
public sealed class Material : BaseEntity, IOwnedEntity
{
    private Material()
    {
    }

    public Material(Guid ownerUserId, string name, string? code = null, string? description = null)
    {
        if (ownerUserId == Guid.Empty)
        {
            throw new DomainException("Owner user ID cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Material name is required.");
        }

        OwnerUserId = ownerUserId;
        Name = name.Trim();
        Code = string.IsNullOrWhiteSpace(code) ? null : code.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }

    public Guid OwnerUserId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string? Code { get; private set; }

    public string? Description { get; private set; }

    public bool IsOwnedBy(Guid userId) => userId != Guid.Empty && OwnerUserId == userId;
}