using ChefExpress.Application.Abstractions.Persistence;
using ChefExpress.Application.Common;

namespace ChefExpress.Application.Professionals.Search;

internal sealed class ProfessionalSearchService(IProfessionalSearchRepository repository, TimeProvider clock)
    : IProfessionalSearchService
{
    public async Task<Result<PagedResult<ProfessionalCard>>> SearchAsync(
        ProfessionalSearchRequest request, CancellationToken cancellationToken = default)
    {
        var (criteria, errors) = ProfessionalSearchValidator.Validate(request, clock.Today());
        if (criteria is null)
            return Error.Validation(errors);

        return await repository.SearchAsync(criteria, cancellationToken);
    }

    public async Task<Result<ProfessionalPublicProfile>> GetPublicProfileAsync(
        Guid profileId, CancellationToken cancellationToken = default)
    {
        var profile = await repository.GetPublicProfileAsync(profileId, clock.Today(), cancellationToken);
        return profile is null ? ProfessionalErrors.NotFound : profile;
    }

    public Task<IReadOnlyList<SkillResponse>> GetSkillsAsync(CancellationToken cancellationToken = default) =>
        repository.GetSkillsAsync(cancellationToken);
}
