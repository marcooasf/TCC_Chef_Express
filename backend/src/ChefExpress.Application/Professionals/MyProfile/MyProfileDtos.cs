using ChefExpress.Application.Professionals.Search;
using ChefExpress.Domain.Professionals;

namespace ChefExpress.Application.Professionals.MyProfile;

/// <summary>
/// Body of <c>PUT /api/professionals/me</c>. The screen always sends the whole form, so every field
/// is replaced (fields are nullable only so the validator can answer "Informe ..." instead of a generic 400).
/// </summary>
public sealed record UpdateMyProfileRequest(
    string? Description,
    decimal? BasePrice,
    string? City,
    string? State,
    string? Neighborhood,
    IReadOnlyList<int>? SkillIds);

/// <summary>What the professional sees on the "Meu Perfil" screen.</summary>
/// <param name="IsComplete">False while address, price or skills are missing: the profile is not in the search yet.</param>
/// <param name="HasLocation">False when the map service did not find the city; the search still works by city/UF.</param>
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
