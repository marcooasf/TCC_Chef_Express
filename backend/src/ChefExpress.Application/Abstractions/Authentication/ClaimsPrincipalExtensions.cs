using System.Security.Claims;

using ChefExpress.Domain.Users;

namespace ChefExpress.Application.Abstractions.Authentication;

public static class ClaimsPrincipalExtensions
{
    public static Guid? GetUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirst(AuthClaims.UserId)?.Value, out var id) ? id : null;

    public static UserRole? GetUserRole(this ClaimsPrincipal user) =>
        Enum.TryParse<UserRole>(user.FindFirst(AuthClaims.Role)?.Value, out var role) && Enum.IsDefined(role) ? role : null;
}
