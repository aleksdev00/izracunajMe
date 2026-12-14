using DCFormaCalc.Domain.Common;

namespace DCFormaCalc.Domain.Entities;

/// <summary>
/// Individual manufacturing part boundary belonging to a cabinet. Cut-list geometry will be added in Phase 1+.
/// </summary>
public sealed class CabinetComponent : BaseEntity, IOwnedEntity
{
    private CabinetComponent()
    {
    }

    public CabinetComponent(Guid ownerUserId, Guid cabinetId, string name)
    {
        if (ownerUserId == Guid.Empty)
        {
            throw new DomainException("Owner user ID cannot be empty.");
        }

        if (cabinetId == Guid.Empty)
        {
            throw new DomainException("Cabinet ID cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Component name is required.");
        }

        OwnerUserId = ownerUserId;
        CabinetId = cabinetId;
        Name = name.Trim();
    }

    public Guid OwnerUserId { get; private set; }

    public Guid CabinetId { get; private set; }

    public string Name { get; private set; } = string.Empty;
}
