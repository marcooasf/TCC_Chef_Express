using System.Security.Claims;

using ChefExpress.Domain.Users;
using ChefExpress.Infrastructure.Authentication;

using Microsoft.IdentityModel.JsonWebTokens;

namespace ChefExpress.UnitTests.Infrastructure;

/// <summary>
/// Proves that [Authorize(Roles = ...)] will work: a token issued at login, checked with the same rules
/// the API uses, is recognized as the right kind of user.
/// </summary>
public sealed class RoleAuthorizationTests
{
    private static readonly JwtOptions Options = new()
    {
        Issuer = "test-issuer",
        Audience = "test-audience",
        Key = "unit-test-key-that-is-long-enough-for-hs256!!",
        ExpirationMinutes = 60
    };

    private static async Task<ClaimsPrincipal> SignInAndValidateAsync(UserRole role)
    {
        var user = User.Create("Maria", "maria@example.com", "hash", role);
        var token = new JwtTokenService(Microsoft.Extensions.Options.Options.Create(Options), TimeProvider.System)
            .CreateAccessToken(user);

        var result = await new JsonWebTokenHandler()
            .ValidateTokenAsync(token.Value, Options.CreateValidationParameters());

        Assert.True(result.IsValid, result.Exception?.Message);
        return new ClaimsPrincipal(result.ClaimsIdentity);
    }

    [Fact]
    public async Task Professional_token_passes_a_professional_only_route()
    {
        var user = await SignInAndValidateAsync(UserRole.Professional);

        // IsInRole is what [Authorize(Roles = ...)] calls behind the scenes.
        Assert.True(user.IsInRole(nameof(UserRole.Professional)));
        Assert.False(user.IsInRole(nameof(UserRole.Client)));
    }

    [Fact]
    public async Task Client_token_is_refused_by_a_professional_only_route()
    {
        var user = await SignInAndValidateAsync(UserRole.Client);

        Assert.True(user.IsInRole(nameof(UserRole.Client)));
        Assert.False(user.IsInRole(nameof(UserRole.Professional)));
    }

    [Fact]
    public async Task User_name_is_read_from_the_token()
    {
        var user = await SignInAndValidateAsync(UserRole.Client);

        Assert.Equal("Maria", user.Identity?.Name);
    }
}
