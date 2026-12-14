using DCFormaCalc.Domain.Common;

namespace DCFormaCalc.Domain.Entities;

/// <summary>
/// Sheet/board specification boundary linked to a material. Manufacturing allowances will be added in Phase 1+.
/// </summary>
public sealed class BoardSpecification : BaseEntity, IOwnedEntity
{
    private BoardSpecification()
    {
    }

    public BoardSpecification(Guid ownerUserId, Guid materialId, string name)
    {
        if (ownerUserId == Guid.Empty)
        {
            throw new DomainException("Owner user ID cannot be empty.");
        }

        if (materialId == Guid.Empty)
        {
            throw new DomainException("Material ID cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Board specification name is required.");
        }

        OwnerUserId = ownerUserId;
        MaterialId = materialId;
        Name = name.Trim();
    }

    public Guid OwnerUserId { get; private set; }

    public Guid MaterialId { get; private set; }

    public string Name { get; private set; } = string.Empty;
}
