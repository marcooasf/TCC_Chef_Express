using ChefExpress.Domain.Geography;
using ChefExpress.Domain.Professionals;

namespace ChefExpress.Application.Professionals.Search;

/// <summary>
/// Query string of <c>GET /api/professionals</c>. Every filter is optional and they combine (AND).
/// Location: either <see cref="State"/>/<see cref="City"/> (text), or a point from the browser
/// (<see cref="Latitude"/>/<see cref="Longitude"/>) with <see cref="RadiusKm"/>, which also sorts by distance.
/// <see cref="Period"/> (Morning, Afternoon or Evening) keeps only days free in that period: the filtered
/// <see cref="Date"/>, or any future day when there is no date.
/// </summary>
public sealed record ProfessionalSearchRequest(
    int? SkillId = null,
    DateOnly? Date = null,
    DayPeriods? Period = null,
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
    DayPeriods? Period,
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
/// <param name="PhotoUrl">Profile picture (site-relative path or https URL); null = show initials.</param>
/// <param name="NextAvailableDate">The filtered date, or the first free day from today (in the filtered period, if any).</param>
/// <param name="NextAvailablePeriods">Periods free on <paramref name="NextAvailableDate"/>, in day order.</param>
/// <param name="DistanceKm">Only when searching around a point; 1 decimal.</param>
/// <param name="AverageRating">Null until the profile has reviews (task 16).</param>
public sealed record ProfessionalCard(
    Guid Id,
    string Name,
    string? PhotoUrl,
    string? Description,
    string City,
    string State,
    string? Neighborhood,
    decimal BasePrice,
    IReadOnlyList<SkillResponse> Skills,
    DateOnly? NextAvailableDate,
    IReadOnlyList<DayPeriods> NextAvailablePeriods,
    double? DistanceKm,
    double? AverageRating,
    int ReviewCount);

/// <summary>Public page of a professional (task 11).</summary>
/// <param name="AvailableDates">Free days from today on (booked days are left out), up to 90.</param>
public sealed record ProfessionalPublicProfile(
    Guid Id,
    string Name,
    string? PhotoUrl,
    string? Description,
    string City,
    string State,
    string? Neighborhood,
    decimal BasePrice,
    IReadOnlyList<SkillResponse> Skills,
    IReadOnlyList<AvailableDay> AvailableDates,
    double? AverageRating,
    int ReviewCount,
    DateTime MemberSince,
    IReadOnlyList<PublicReview> Reviews);

/// <summary>A review on the public profile (task 16): only the client's first name is shown.</summary>
public sealed record PublicReview(int Rating, string? Comment, string ClientFirstName, DateTime CreatedAt);

/// <summary>A free day and its free periods, in day order.</summary>
public sealed record AvailableDay(DateOnly Date, IReadOnlyList<DayPeriods> Periods);
