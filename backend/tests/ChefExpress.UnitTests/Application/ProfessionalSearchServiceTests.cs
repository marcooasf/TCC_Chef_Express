using ChefExpress.Application.Abstractions.Persistence;
using ChefExpress.Application.Common;
using ChefExpress.Application.Professionals;
using ChefExpress.Application.Professionals.Search;
using ChefExpress.Domain.Geography;
using ChefExpress.Domain.Professionals;

namespace ChefExpress.UnitTests.Application;

public sealed class ProfessionalSearchServiceTests
{
    // 2026-12-01 01:30 UTC is still 2026-11-30 in Brasília (UTC-3).
    private static readonly FixedClock Clock = new(new DateTimeOffset(2026, 12, 1, 1, 30, 0, TimeSpan.Zero));
    private static readonly DateOnly Today = new(2026, 11, 30);

    [Fact]
    public void Today_follows_Brasilia_time_not_UTC()
    {
        Assert.Equal(Today, Clock.Today());
    }

    [Fact]
    public async Task Empty_request_uses_defaults()
    {
        var (service, repository) = Create();

        var result = await service.SearchAsync(new ProfessionalSearchRequest());

        Assert.True(result.IsSuccess);
        Assert.Equal(
            new ProfessionalSearchCriteria(Today, null, null, null, null, null, null, null, 30, 1, 12),
            repository.LastCriteria);
    }

    [Fact]
    public async Task Filters_are_normalised()
    {
        var (service, repository) = Create();

        await service.SearchAsync(new ProfessionalSearchRequest(
            SkillId: 2, Date: Today, Period: DayPeriods.Evening, MaxPrice: 300, State: " sc ", City: "  Blumenau ",
            Latitude: -26.9, Longitude: -49.06, RadiusKm: 10, Page: 2, PageSize: 6));

        Assert.Equal(
            new ProfessionalSearchCriteria(Today, 2, Today, DayPeriods.Evening, 300, "SC", "Blumenau", new GeoPoint(-26.9, -49.06), 10, 2, 6),
            repository.LastCriteria);
    }

    [Theory]
    [InlineData("date")]
    [InlineData("period")]
    [InlineData("maxPrice")]
    [InlineData("state")]
    [InlineData("skillId")]
    [InlineData("pageSize")]
    [InlineData("page")]
    public async Task Invalid_filters_return_field_errors(string field)
    {
        var (service, repository) = Create();
        var request = field switch
        {
            "date" => new ProfessionalSearchRequest(Date: Today.AddDays(-1)),
            "period" => new ProfessionalSearchRequest(Period: (DayPeriods)8),
            "maxPrice" => new ProfessionalSearchRequest(MaxPrice: 0),
            "state" => new ProfessionalSearchRequest(State: "XX"),
            "skillId" => new ProfessionalSearchRequest(SkillId: 0),
            "pageSize" => new ProfessionalSearchRequest(PageSize: 51),
            _ => new ProfessionalSearchRequest(Page: 0),
        };

        var result = await service.SearchAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal([field], result.Error.Details!.Keys);
        Assert.Null(repository.LastCriteria);
    }

    [Theory]
    [InlineData(-26.9, null, null, "latitude")]          // only one coordinate
    [InlineData(-95.0, -49.0, null, "latitude")]         // out of range
    [InlineData(null, null, 10.0, "radiusKm")]           // radius without a point
    [InlineData(-26.9, -49.0, 500.0, "radiusKm")]        // radius too large
    public async Task Location_rules(double? lat, double? lon, double? radius, string field)
    {
        var (service, _) = Create();

        var result = await service.SearchAsync(new ProfessionalSearchRequest(Latitude: lat, Longitude: lon, RadiusKm: radius));

        Assert.False(result.IsSuccess);
        Assert.Contains(field, result.Error.Details!.Keys);
    }

    [Fact]
    public async Task Missing_profile_is_not_found()
    {
        var (service, _) = Create();

        var result = await service.GetPublicProfileAsync(Guid.NewGuid());

        Assert.Equal(ProfessionalErrors.NotFound, result.Error);
    }

    private static (ProfessionalSearchService Service, FakeRepository Repository) Create()
    {
        var repository = new FakeRepository();
        return (new ProfessionalSearchService(repository, Clock), repository);
    }

    private sealed class FakeRepository : IProfessionalSearchRepository
    {
        public ProfessionalSearchCriteria? LastCriteria { get; private set; }

        public Task<PagedResult<ProfessionalCard>> SearchAsync(ProfessionalSearchCriteria criteria, CancellationToken cancellationToken = default)
        {
            LastCriteria = criteria;
            return Task.FromResult(new PagedResult<ProfessionalCard>([], criteria.Page, criteria.PageSize, 0));
        }

        public Task<ProfessionalPublicProfile?> GetPublicProfileAsync(Guid profileId, DateOnly today, CancellationToken cancellationToken = default) =>
            Task.FromResult<ProfessionalPublicProfile?>(null);

        public Task<IReadOnlyList<SkillResponse>> GetSkillsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SkillResponse>>([]);
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
