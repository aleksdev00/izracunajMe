using Microsoft.AspNetCore.Identity;

namespace DCFormaCalc.Infrastructure.Identity;

/// <summary>
/// ASP.NET Core Identity role entity persisted in PostgreSQL.
/// </summary>
public sealed class ApplicationRole : IdentityRole<Guid>
{
}
