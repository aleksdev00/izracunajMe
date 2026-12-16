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

    public BoardSpecification(Guid ownerUserId, Guid materialId, string name, int thicknessMm, int widthMm, int heightMm, string? grade = null)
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

        if (thicknessMm <= 0 || widthMm <= 0 || heightMm <= 0)
        {
            throw new DomainException("Board dimensions must be positive.");
        }

        OwnerUserId = ownerUserId;
        MaterialId = materialId;
        Name = name.Trim();
        ThicknessMm = thicknessMm;
        WidthMm = widthMm;
        HeightMm = heightMm;
        Grade = string.IsNullOrWhiteSpace(grade) ? null : grade.Trim();
    }

    public Guid OwnerUserId { get; private set; }

    public Guid MaterialId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public int ThicknessMm { get; private set; }

    public int WidthMm { get; private set; }

    public int HeightMm { get; private set; }

    public string? Grade { get; private set; }

    public bool IsOwnedBy(Guid userId) => userId != Guid.Empty && OwnerUserId == userId;
}