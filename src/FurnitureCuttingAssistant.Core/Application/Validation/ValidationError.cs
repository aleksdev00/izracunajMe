namespace FurnitureCuttingAssistant.Core.Application.Validation;

public sealed record ValidationError(ValidationErrorCode Code, string? Field = null);
