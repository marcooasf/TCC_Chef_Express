namespace ChefExpress.Application.Abstractions.Authentication;

/// <summary>
/// Claim names written into the JWT (by the token adapter in Infrastructure) and read back by the API.
/// They are the contract between both sides, so they live with the <see cref="ITokenService"/> port.
/// </summary>
public static class AuthClaims
{
    public const string UserId = "sub";
    public const string Role = "role";
}
