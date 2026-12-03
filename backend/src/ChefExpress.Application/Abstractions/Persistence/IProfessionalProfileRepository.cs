using ChefExpress.Domain.Professionals;

namespace ChefExpress.Application.Abstractions.Persistence;


public interface IProfessionalProfileRepository
{

    Task<ProfessionalProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);


    Task<IReadOnlyList<Skill>> GetSkillsByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);

    /// <summary>The profile with its agenda days from <paramref name="from"/> on (past days are not loaded), or null.</summary>
    Task<ProfessionalProfile?> GetWithAgendaByUserIdAsync(Guid userId, DateOnly from, CancellationToken cancellationToken = default);

    /// <summary>The profile (by its own id, as in the public profile) with its user, skills and agenda from <paramref name="from"/> on; or null.</summary>
    Task<ProfessionalProfile?> GetWithAgendaByIdAsync(Guid profileId, DateOnly from, CancellationToken cancellationToken = default);
}
