using ChefExpress.Domain.Geography;

namespace ChefExpress.Application.Professionals.Search;

/// <summary>
/// Query string of <c>GET /api/professionals</c>. Every filter is optional and they combine (AND).
/// Location: either <see cref="State"/>/<see cref="City"/> (text), or a point from the browser
/// (<see cref="Latitude"/>/<see cref="Longitude"/>) with <see cref="RadiusKm"/>, which also sorts by distance.
/// </summary>
public sealed record ProfessionalSearchRequest(
    int? SkillId = null,
    DateOnly? Date = null,
    decimal? MaxPrice = null,
    string? State = null,
    string? City = null,
    double? Latitude = null,
    double? Longitude = null,
    double? RadiusKm = null,
    int? Page = null,
    int? PageSize = null);

/// <summary>Validated filters handed to the repository.</summary>
public sealed record ProfessionalSearchCriteria(
    DateOnly Today,
    int? SkillId,
    DateOnly? Date,
    decimal? MaxPrice,
    string? State,
    string? City,
    GeoPoint? Origin,
    double RadiusKm,
    int Page,
    int PageSize);

public sealed record SkillResponse(int Id, string Name);

/// <summary>Card in the search results.</summary>
/// <param name="Id">Profile id (use it for <c>GET /api/professionals/{id}</c>).</param>
/// <param name="NextAvailableDate">The filtered date, or the first free day from today.</param>
/// <param name="DistanceKm">Only when searching around a point; 1 decimal.</param>
/// <param name="AverageRating">Null until the profile has reviews (task 16).</param>
public sealed record ProfessionalCard(
    Guid Id,
    string Name,
    string? Description,
    string City,
    string State,
    string? Neighborhood,
    decimal BasePrice,
    IReadOnlyList<SkillResponse> Skills,
    DateOnly? NextAvailableDate,
    double? DistanceKm,
    double? AverageRating,
    int ReviewCount);

/// <summary>Public page of a professional (task 11).</summary>
/// <param name="AvailableDates">Free days from today on (booked days are left out), up to 90.</param>
public sealed record ProfessionalPublicProfile(
    Guid Id,
    string Name,
    string? Description,
    string City,
    string State,
    string? Neighborhood,
    decimal BasePrice,
    IReadOnlyList<SkillResponse> Skills,
    IReadOnlyList<DateOnly> AvailableDates,
    double? AverageRating,
    int ReviewCount,
    DateTime MemberSince);
