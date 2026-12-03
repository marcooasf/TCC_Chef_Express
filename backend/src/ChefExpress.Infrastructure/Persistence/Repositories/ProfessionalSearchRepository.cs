using ChefExpress.Application.Abstractions.Persistence;
using ChefExpress.Application.Common;
using ChefExpress.Application.Professionals.Search;
using ChefExpress.Domain.Geography;
using ChefExpress.Domain.Professionals;
using ChefExpress.Infrastructure.Persistence.Queries;

using Microsoft.EntityFrameworkCore;

namespace ChefExpress.Infrastructure.Persistence.Repositories;

/// <summary>
/// Search and public profile, fully in SQL (filters, count, sort and page). City comparisons rely on the
/// column collation (MariaDB's default utf8mb4 collation ignores case and accents: "jaragua" = "Jaraguá").
/// A day counts only for its free periods: offered and not booked. BookedPeriods is always inside Periods,
/// so the free ones are <c>Periods ^ BookedPeriods</c> (XOR), which MariaDB computes directly on the tinyint.
/// </summary>
internal sealed class ProfessionalSearchRepository(AppDbContext db) : IProfessionalSearchRepository
{
    private const int PublicProfileMaxDates = 90;
    private const int PublicProfileMaxReviews = 10;

    public async Task<PagedResult<ProfessionalCard>> SearchAsync(
        ProfessionalSearchCriteria criteria, CancellationToken cancellationToken = default)
    {
        var today = criteria.Today;
        // None matches every day ((x & 0) == 0), so "no period filter" needs no separate query.
        var period = criteria.Period ?? DayPeriods.None;
        var query = Listed(db.ProfessionalProfiles.AsNoTracking())
            .Where(p => p.AvailableDates.Any(d => d.Date >= today
                && (d.Periods ^ d.BookedPeriods) != DayPeriods.None
                && ((d.Periods ^ d.BookedPeriods) & period) == period));

        if (criteria.SkillId is { } skillId)
            query = query.Where(p => p.Skills.Any(s => s.Id == skillId));
        if (criteria.Date is { } date)
            query = query.Where(p => p.AvailableDates.Any(d => d.Date == date
                && (d.Periods ^ d.BookedPeriods) != DayPeriods.None
                && ((d.Periods ^ d.BookedPeriods) & period) == period));
        if (criteria.MaxPrice is { } maxPrice)
            query = query.Where(p => p.BasePrice <= maxPrice);
        if (criteria.State is { } state)
            query = query.Where(p => p.State == state);
        if (criteria.City is { } city)
            query = query.Where(p => p.City == city);
        if (criteria.Origin is { } origin)
            query = query.WithinRadius(origin, criteria.RadiusKm);

        var total = await query.CountAsync(cancellationToken);
        if (total == 0)
            return new PagedResult<ProfessionalCard>([], criteria.Page, criteria.PageSize, 0);

        var ordered = criteria.Origin is { } point
            ? query.OrderByDistanceFrom(point).ThenBy(p => p.Id)
            : query.OrderBy(p => p.BasePrice).ThenBy(p => p.User.Name).ThenBy(p => p.Id);

        var firstDay = criteria.Date ?? today;
        var rows = await ordered
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .Select(p => new
            {
                p.Id,
                p.User.Name,
                p.PhotoUrl,
                p.Description,
                p.City,
                p.State,
                p.Neighborhood,
                p.BasePrice,
                p.Latitude,
                p.Longitude,
                // Task 16: scalar subqueries on the reviews (one row per completed and reviewed order).
                Rating = db.Reviews.Where(r => r.ProfessionalProfileId == p.Id).Average(r => (double?)r.Rating),
                Reviews = db.Reviews.Count(r => r.ProfessionalProfileId == p.Id),
                Skills = p.Skills.OrderBy(s => s.Name).Select(s => new SkillResponse(s.Id, s.Name)).ToList(),
                // Two scalar subqueries: MariaDB has no LATERAL join for a "first row" projection.
                NextDate = p.AvailableDates
                    .Where(d => d.Date >= firstDay
                        && (d.Periods ^ d.BookedPeriods) != DayPeriods.None
                        && ((d.Periods ^ d.BookedPeriods) & period) == period)
                    .OrderBy(d => d.Date)
                    .Select(d => (DateOnly?)d.Date)
                    .FirstOrDefault(),
                NextPeriods = p.AvailableDates
                    .Where(d => d.Date >= firstDay
                        && (d.Periods ^ d.BookedPeriods) != DayPeriods.None
                        && ((d.Periods ^ d.BookedPeriods) & period) == period)
                    .OrderBy(d => d.Date)
                    .Select(d => (DayPeriods?)(d.Periods ^ d.BookedPeriods))
                    .FirstOrDefault(),
            })
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        var items = rows.Select(r => new ProfessionalCard(
            r.Id,
            r.Name,
            r.PhotoUrl,
            r.Description,
            r.City,
            r.State,
            r.Neighborhood,
            r.BasePrice,
            r.Skills,
            r.NextDate,
            (r.NextPeriods ?? DayPeriods.None).Split(),
            criteria.Origin is { } from && r.Latitude is { } lat && r.Longitude is { } lon
                ? Math.Round(from.DistanceKmTo(new GeoPoint(lat, lon)), 1)
                : null,
            AverageRating: r.Rating is { } avg ? Math.Round(avg, 1) : null,
            ReviewCount: r.Reviews)).ToList();

        return new PagedResult<ProfessionalCard>(items, criteria.Page, criteria.PageSize, total);
    }

    public async Task<ProfessionalPublicProfile?> GetPublicProfileAsync(
        Guid profileId, DateOnly today, CancellationToken cancellationToken = default)
    {
        var row = await Listed(db.ProfessionalProfiles.AsNoTracking())
            .Where(p => p.Id == profileId)
            .Select(p => new
            {
                p.Id,
                p.User.Name,
                p.PhotoUrl,
                p.Description,
                p.City,
                p.State,
                p.Neighborhood,
                p.BasePrice,
                MemberSince = p.User.CreatedAt,
                Rating = db.Reviews.Where(r => r.ProfessionalProfileId == p.Id).Average(r => (double?)r.Rating),
                ReviewCount = db.Reviews.Count(r => r.ProfessionalProfileId == p.Id),
                Skills = p.Skills.OrderBy(s => s.Name).Select(s => new SkillResponse(s.Id, s.Name)).ToList(),
                Dates = p.AvailableDates
                    .Where(d => d.Date >= today && (d.Periods ^ d.BookedPeriods) != DayPeriods.None)
                    .OrderBy(d => d.Date)
                    .Select(d => new { d.Date, Periods = d.Periods ^ d.BookedPeriods })
                    .Take(PublicProfileMaxDates)
                    .ToList(),
            })
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
            return null;

        // Latest reviews with the client's first name only (privacy).
        var reviews = await db.Reviews.AsNoTracking()
            .Where(r => r.ProfessionalProfileId == profileId)
            .OrderByDescending(r => r.CreatedAt)
            .Take(PublicProfileMaxReviews)
            .Join(db.Orders, r => r.OrderId, o => o.Id, (r, o) => new { r.Rating, r.Comment, r.CreatedAt, o.Client.Name })
            .ToListAsync(cancellationToken);

        return new ProfessionalPublicProfile(
            row.Id, row.Name, row.PhotoUrl, row.Description, row.City, row.State, row.Neighborhood, row.BasePrice,
            row.Skills, row.Dates.Select(d => new AvailableDay(d.Date, d.Periods.Split())).ToList(),
            row.Rating is { } avg ? Math.Round(avg, 1) : null, row.ReviewCount, row.MemberSince,
            [.. reviews.Select(r => new PublicReview(r.Rating, r.Comment, r.Name.Split(' ')[0], r.CreatedAt))]);
    }

    public async Task<IReadOnlyList<SkillResponse>> GetSkillsAsync(CancellationToken cancellationToken = default) =>
        await db.Skills.AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new SkillResponse(s.Id, s.Name))
            .ToListAsync(cancellationToken);

    /// <summary>Profiles complete enough to be shown: address, price and at least one skill.</summary>
    private static IQueryable<ProfessionalProfile> Listed(IQueryable<ProfessionalProfile> query) =>
        query.Where(p => p.City != "" && p.State != "" && p.BasePrice > 0 && p.Skills.Any());
}
