using ChefExpress.Application.Common;
using ChefExpress.Application.Professionals.Search;

namespace ChefExpress.Application.Abstractions.Persistence;

/// <summary>Read-only queries behind the search (task 9) and the public profile (task 11).</summary>
public interface IProfessionalSearchRepository
{
    Task<PagedResult<ProfessionalCard>> SearchAsync(ProfessionalSearchCriteria criteria, CancellationToken cancellationToken = default);

    /// <summary>Null when the profile does not exist or is not complete (no address, price or skill).</summary>
    Task<ProfessionalPublicProfile?> GetPublicProfileAsync(Guid profileId, DateOnly today, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SkillResponse>> GetSkillsAsync(CancellationToken cancellationToken = default);
}
