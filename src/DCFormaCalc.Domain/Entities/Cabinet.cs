using DCFormaCalc.Domain.Common;

namespace DCFormaCalc.Domain.Entities;

/// <summary>
/// Cabinet unit boundary within a kitchen. Parametric dimensions and construction rules will be added in Phase 1+.
/// </summary>
public sealed class Cabinet : BaseEntity, IOwnedEntity
{
    private Cabinet()
    {
    }

    public Cabinet(Guid ownerUserId, Guid kitchenId, string name)
    {
        if (ownerUserId == Guid.Empty)
        {
            throw new DomainException("Owner user ID cannot be empty.");
        }

        if (kitchenId == Guid.Empty)
        {
            throw new DomainException("Kitchen ID cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Cabinet name is required.");
        }

        OwnerUserId = ownerUserId;
        KitchenId = kitchenId;
        Name = name.Trim();
    }

    public Guid OwnerUserId { get; private set; }

    public Guid KitchenId { get; private set; }

    public string Name { get; private set; } = string.Empty;
}
