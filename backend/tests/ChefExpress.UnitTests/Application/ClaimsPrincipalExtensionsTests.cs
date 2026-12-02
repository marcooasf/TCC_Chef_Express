using System.Security.Claims;

using ChefExpress.Application.Abstractions.Authentication;
using ChefExpress.Domain.Users;

namespace ChefExpress.UnitTests.Application;

public sealed class ClaimsPrincipalExtensionsTests
{
    private static ClaimsPrincipal Principal(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, authenticationType: "Bearer", nameType: "name", roleType: AuthClaims.Role));

    [Fact]
    public void GetUserId_returns_the_id_from_the_token()
    {
        var id = Guid.NewGuid();

        Assert.Equal(id, Principal(new Claim(AuthClaims.UserId, id.ToString())).GetUserId());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-guid")]
    public void GetUserId_returns_null_when_the_id_is_missing_or_invalid(string? value)
    {
        var user = value is null ? Principal() : Principal(new Claim(AuthClaims.UserId, value));

        Assert.Null(user.GetUserId());
    }

    [Theory]
    [InlineData("Client", UserRole.Client)]
    [InlineData("Professional", UserRole.Professional)]
    public void GetUserRole_returns_the_role_from_the_token(string value, UserRole expected) =>
        Assert.Equal(expected, Principal(new Claim(AuthClaims.Role, value)).GetUserRole());

    [Theory]
    [InlineData(null)]
    [InlineData("Admin")]
    [InlineData("99")]
    public void GetUserRole_returns_null_for_missing_or_unknown_roles(string? value)
    {
        var user = value is null ? Principal() : Principal(new Claim(AuthClaims.Role, value));

        Assert.Null(user.GetUserRole());
    }
}
