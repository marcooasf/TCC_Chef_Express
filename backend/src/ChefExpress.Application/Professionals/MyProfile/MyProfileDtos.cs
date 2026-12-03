using ChefExpress.Application.Professionals.Search;
using ChefExpress.Domain.Professionals;

namespace ChefExpress.Application.Professionals.MyProfile;


public sealed record UpdateMyProfileRequest(
    string? Description,
    decimal? BasePrice,
    string? City,
    string? State,
    string? Neighborhood,
    IReadOnlyList<int>? SkillIds);


public sealed record MyProfileResponse(
    Guid Id,
    string Name,
    string? PhotoUrl,
    string? Description,
    string City,
    string State,
    string? Neighborhood,
    decimal BasePrice,
    IReadOnlyList<SkillResponse> Skills,
    bool IsComplete,
    bool HasLocation,
    DateTime UpdatedAt)
{
    public static MyProfileResponse From(ProfessionalProfile profile) => new(
        profile.Id,
        profile.User.Name,
        profile.PhotoUrl,
        profile.Description,
        profile.City,
        profile.State,
        profile.Neighborhood,
        profile.BasePrice,
        [.. profile.Skills.OrderBy(s => s.Name).Select(s => new SkillResponse(s.Id, s.Name))],
        profile.IsComplete,
        profile.Location is not null,
        profile.UpdatedAt);
}
