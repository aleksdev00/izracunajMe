using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Core.Domain.Entities;

namespace FurnitureCuttingAssistant.Core.Domain.Validation;

public static class ProjectValidator
{
    public static ValidationResult Validate(Project project)
    {
        ArgumentNullException.ThrowIfNull(project);

        return string.IsNullOrWhiteSpace(project.Name) || project.Name.Trim().Length > ProductionInputLimits.NameLength || project.Note?.Length > ProductionInputLimits.NoteLength
            ? ValidationResult.Invalid(new ValidationError(ValidationErrorCode.ProjectNameRequired, nameof(Project.Name)))
            : ValidationResult.Valid();
    }
}
