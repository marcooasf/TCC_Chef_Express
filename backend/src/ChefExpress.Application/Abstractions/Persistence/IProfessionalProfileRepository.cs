using ChefExpress.Domain.Professionals;

namespace ChefExpress.Application.Abstractions.Persistence;


public interface IProfessionalProfileRepository
{
    
    Task<ProfessionalProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    
    Task<IReadOnlyList<Skill>> GetSkillsByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);
}
