namespace DCFormaCalc.Infrastructure.Identity;

/// <summary>
/// Configuration options for JWT Bearer token generation and validation.
/// SigningKey must be supplied via User Secrets, environment variables, or a secret store.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "DCFormaCalc.API";

    public string Audience { get; set; } = "DCFormaCalc.Mobile";

    public string SigningKey { get; set; } = string.Empty;

    public int AccessTokenExpirationMinutes { get; set; } = 60;
}
