using ChefExpress.Domain.Users;

namespace ChefExpress.Application.Auth;


public sealed record RegisterRequest(string? Name, string? Email, string? Password, UserRole? Role);

public sealed record LoginRequest(string? Email, string? Password);

public sealed record UserResponse(Guid Id, string Name, string Email, UserRole Role, DateTime CreatedAt)
{
    public static UserResponse From(User user) => new(user.Id, user.Name, user.Email, user.Role, user.CreatedAt);
}


public sealed record AuthResponse(string AccessToken, DateTime ExpiresAt, UserResponse User);
