using DCFormaCalc.Domain.Common;

namespace DCFormaCalc.Domain.Entities;

/// <summary>
/// Construction rule set boundary owned by a user account. Joinery/calculation formulas are deferred to Phase 1+.
/// </summary>
public sealed class ConstructionRule : BaseEntity, IOwnedEntity
{
    private ConstructionRule()
    {
    }

    public ConstructionRule(Guid ownerUserId, string name, string? description = null)
    {
        if (ownerUserId == Guid.Empty)
        {
            throw new DomainException("Owner user ID cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Construction rule name is required.");
        }

        OwnerUserId = ownerUserId;
        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }

    public Guid OwnerUserId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }
}
