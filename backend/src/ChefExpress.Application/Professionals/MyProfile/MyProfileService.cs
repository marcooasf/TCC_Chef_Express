using ChefExpress.Application.Abstractions.Persistence;
using ChefExpress.Application.Common;

namespace ChefExpress.Application.Professionals.MyProfile;

internal sealed class MyProfileService(
    IProfessionalProfileRepository profiles,
    IProfileLocationService locationService,
    IUnitOfWork unitOfWork) : IMyProfileService
{
    public async Task<Result<MyProfileResponse>> GetAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        return profile is null ? ProfessionalErrors.NotFound : MyProfileResponse.From(profile);
    }

    public async Task<Result<MyProfileResponse>> UpdateAsync(
        Guid userId, UpdateMyProfileRequest request, CancellationToken cancellationToken = default)
    {
        var errors = MyProfileValidator.Validate(request);
        if (errors.Count > 0)
            return Error.Validation(errors);

        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        if (profile is null)
            return ProfessionalErrors.NotFound;

        var skillIds = request.SkillIds!.Distinct().ToList();
        var skills = await profiles.GetSkillsByIdsAsync(skillIds, cancellationToken);
        if (skills.Count != skillIds.Count)
            return Error.Validation(new Dictionary<string, string[]>
            {
                ["skillIds"] = ["Uma ou mais especialidades não existem. Atualize a página e tente de novo."]
            });

        profile.UpdateDetails(request.Description!, request.BasePrice!.Value);
        profile.SetSkills(skills);

        // Only asks the map service when the address really changed. If it fails, the profile is
        // saved anyway (HasLocation = false) and the search falls back to city/UF.
        if (profile.UpdateAddress(request.City!, request.State!, request.Neighborhood))
            await locationService.RefreshLocationAsync(profile, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return MyProfileResponse.From(profile);
    }
}
