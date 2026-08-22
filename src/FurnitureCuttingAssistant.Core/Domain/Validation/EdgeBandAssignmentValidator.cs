using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;

namespace FurnitureCuttingAssistant.Core.Domain.Validation;

public static class EdgeBandAssignmentValidator
{
    public static ValidationResult Validate(EdgeBandAssignment assignment)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        var errors = new List<ValidationError>();

        if (assignment.PartId == Guid.Empty)
            errors.Add(new(ValidationErrorCode.EdgeBandAssignmentPartRequired, nameof(EdgeBandAssignment.PartId)));
        if (assignment.EdgeBandId == Guid.Empty)
            errors.Add(new(ValidationErrorCode.EdgeBandAssignmentEdgeBandRequired, nameof(EdgeBandAssignment.EdgeBandId)));
        if (!Enum.IsDefined(assignment.Side))
            errors.Add(new(ValidationErrorCode.EdgeBandAssignmentSideInvalid, nameof(EdgeBandAssignment.Side)));

        return ValidationResult.FromErrors(errors);
    }
}
