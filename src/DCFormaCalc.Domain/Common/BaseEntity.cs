namespace DCFormaCalc.Domain.Common;

/// <summary>
/// Base class for persistent domain entities with identity and UTC audit timestamps.
/// </summary>
public abstract class BaseEntity
{
    protected BaseEntity()
    {
    }

    protected BaseEntity(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("Entity identifier cannot be empty.");
        }

        Id = id;
    }

    public Guid Id { get; protected set; } = Guid.NewGuid();

    public DateTimeOffset CreatedAtUtc { get; protected set; }

    public DateTimeOffset UpdatedAtUtc { get; protected set; }

    public void SetAuditTimestamps(DateTimeOffset createdAtUtc, DateTimeOffset updatedAtUtc)
    {
        if (CreatedAtUtc == default)
        {
            CreatedAtUtc = createdAtUtc;
        }

        UpdatedAtUtc = updatedAtUtc;
    }
}
