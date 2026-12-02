using ChefExpress.Application.Common;

namespace ChefExpress.Application.Professionals.Search;

public interface IProfessionalSearchService
{
    /// <summary>
    /// Complete profiles with at least one free day ahead, filtered by skill, date, price and place.
    /// Sorted by distance when a point is given, otherwise by price (cheapest first).
    /// </summary>
    Task<Result<PagedResult<ProfessionalCard>>> SearchAsync(ProfessionalSearchRequest request, CancellationToken cancellationToken = default);

    Task<Result<ProfessionalPublicProfile>> GetPublicProfileAsync(Guid profileId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SkillResponse>> GetSkillsAsync(CancellationToken cancellationToken = default);
}
