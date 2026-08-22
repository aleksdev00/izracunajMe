using FurnitureCuttingAssistant.Core.Application.Validation;

namespace FurnitureCuttingAssistant.Features.Projects;

public static class ProjectPresentation
{
    public const string NameRequiredMessage = "Unesi naziv projekta.";

    public static string? ValidationMessage(IEnumerable<ValidationError> errors) =>
        errors.Any(error => error.Code == ValidationErrorCode.ProjectNameRequired) ? NameRequiredMessage : null;

    public static string ElementCount(int count) => count == 1 ? "1 element" : $"{count} elemenata";

    public static string LastModified(DateTimeOffset value, DateTimeOffset now)
    {
        var local = value.ToLocalTime().Date;
        var today = now.ToLocalTime().Date;
        if (local == today) return "Izmenjeno danas";
        if (local == today.AddDays(-1)) return "Izmenjeno juče";
        var months = new[] { "jan", "feb", "mar", "apr", "maj", "jun", "jul", "avg", "sep", "okt", "nov", "dec" };
        return $"Izmenjeno {local.Day}. {months[local.Month - 1]}";
    }
}
