using ChefExpress.Domain.Professionals;

namespace ChefExpress.Application.Abstractions.Persistence;

/// <summary>Reads the logged-in professional's own profile for editing (task 6).</summary>
public interface IProfessionalProfileRepository
{
    /// <summary>The profile with its user and skills loaded, or null if the user has no profile.</summary>
    Task<ProfessionalProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>The skills with these ids. Ids that do not exist are simply not returned.</summary>
    Task<IReadOnlyList<Skill>> GetSkillsByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);
}
