namespace DCFormaCalc.Domain.Common;

/// <summary>
/// Marks a domain entity as owned by a specific user account for tenant/account-level isolation.
/// </summary>
public interface IOwnedEntity
{
    Guid OwnerUserId { get; }
}
