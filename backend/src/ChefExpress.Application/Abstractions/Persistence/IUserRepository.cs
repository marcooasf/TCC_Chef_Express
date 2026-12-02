using ChefExpress.Domain.Users;

namespace ChefExpress.Application.Abstractions.Persistence;

public interface IUserRepository
{
    
    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    
    
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);

    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    void Add(User user);
}
