namespace TaskFlow.Infrastructure.Security;

public class JwtOptions
{
    public const string Section = "Jwt";

    public string Issuer { get; set; } = "TaskFlow";
    public string Audience { get; set; } = "TaskFlow";
    /// <summary>Signing key, at least 32 characters. Provide it via environment variable or user-secrets, never commit a real one.</summary>
    public string Secret { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
}
