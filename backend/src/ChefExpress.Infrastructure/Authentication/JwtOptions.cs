using System.Text;

using Microsoft.IdentityModel.Tokens;

namespace ChefExpress.Infrastructure.Authentication;

/// <summary>JWT settings ("Jwt" section). In production, set <c>Jwt__Key</c> via environment variable.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public const int MinKeyBytes = 32; // HMAC-SHA256 needs at least 256 bits

    /// <summary>
    /// Public key used by appsettings.Development.json, docker-compose.yml and .env.example. Anyone can read it in the
    /// repository, so it is refused outside the Development environment.
    /// </summary>
    public const string DevelopmentKey = "dev-only-chefexpress-jwt-key-change-me-in-production-0123456789";

    public string Issuer { get; init; } = "ChefExpress";
    public string Audience { get; init; } = "ChefExpress";
    /// <summary>Secret used to sign tokens (HS256). At least 32 bytes.</summary>
    public string Key { get; init; } = string.Empty;
    public int ExpirationMinutes { get; init; } = 120;

    public SymmetricSecurityKey GetSigningKey() => new(Encoding.UTF8.GetBytes(Key));

    /// <summary>Fails fast at startup instead of issuing unverifiable, weak or publicly known tokens.</summary>
    /// <param name="isDevelopment">Only the Development environment may use <see cref="DevelopmentKey"/>.</param>
    public void EnsureValid(bool isDevelopment)
    {
        if (Encoding.UTF8.GetByteCount(Key) < MinKeyBytes)
            throw new InvalidOperationException(
                $"'{SectionName}:Key' must be configured with at least {MinKeyBytes} bytes (env var Jwt__Key).");
        if (!isDevelopment && Key == DevelopmentKey)
            throw new InvalidOperationException(
                $"'{SectionName}:Key' is the public development key. Set a secret one (env var Jwt__Key), " +
                "e.g. from `openssl rand -base64 48`.");
        if (ExpirationMinutes <= 0)
            throw new InvalidOperationException($"'{SectionName}:ExpirationMinutes' must be positive.");
    }
}
