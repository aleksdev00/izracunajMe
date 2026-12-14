using Microsoft.AspNetCore.Identity;

namespace DCFormaCalc.Infrastructure.Identity;

/// <summary>
/// ASP.NET Core Identity user entity persisted in PostgreSQL.
/// </summary>
public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
