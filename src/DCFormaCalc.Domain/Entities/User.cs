using DCFormaCalc.Domain.Common;

namespace DCFormaCalc.Domain.Entities;

/// <summary>
/// Domain representation of a registered DCFormaCalc user account.
/// Authentication credentials are managed exclusively by ASP.NET Core Identity in Infrastructure.
/// </summary>
public sealed class User : BaseEntity
{
    private User()
    {
    }

    public User(Guid id, string email, string displayName)
        : base(id)
    {
        Email = ValidateRequiredText(email, nameof(email), 256);
        DisplayName = ValidateRequiredText(displayName, nameof(displayName), 120);
    }

    public string Email { get; private set; } = string.Empty;

    public string DisplayName { get; private set; } = string.Empty;

    public void UpdateDisplayName(string displayName)
    {
        DisplayName = ValidateRequiredText(displayName, nameof(displayName), 120);
    }

    private static string ValidateRequiredText(string value, string paramName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"{paramName} cannot be empty.");
        }

        string trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new DomainException($"{paramName} cannot exceed {maxLength} characters.");
        }

        return trimmed;
    }
}
