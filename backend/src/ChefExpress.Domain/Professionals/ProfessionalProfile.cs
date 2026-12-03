using ChefExpress.Domain.Common;
using ChefExpress.Domain.Geography;
using ChefExpress.Domain.Users;

namespace ChefExpress.Domain.Professionals;

/// <summary>
/// Public profile of a professional (story 1). Created empty on Professional sign-up
/// (<see cref="User.Create"/>); editing and agenda endpoints are Module 1 (tasks 6–8).
/// </summary>
public sealed class ProfessionalProfile : Entity
{
    public Guid UserId { get; private set; }
    public User User { get; private set; } = null!;

    public string? Description { get; private set; }
    public string City { get; private set; } = string.Empty;
    public string State { get; private set; } = string.Empty;
    /// <summary>Optional — the location filter granularity is still "[A VERIFICAR]".</summary>
    public string? Neighborhood { get; private set; }
    public decimal BasePrice { get; private set; }

    /// <summary>
    /// Profile picture: a site-relative path (e.g. <c>/images/chefs/ana.jpg</c>) or an https URL.
    /// Null shows the initials. Uploading is task 8; the seed sets it for the test accounts.
    /// </summary>
    public string? PhotoUrl { get; private set; }

    public const int PhotoUrlMaxLength = 500;
    public DateTime UpdatedAt { get; private set; }

    /// <summary>
    /// Approximate location used for proximity search: the centre of the neighbourhood or city
    /// returned by OpenStreetMap, never a street address (LGPD). Null while not geocoded, or when
    /// the lookup failed; the search then falls back to the city/state filter.
    /// </summary>
    public double? Latitude { get; private set; }

    /// <inheritdoc cref="Latitude"/>
    public double? Longitude { get; private set; }

    /// <summary>Stored coordinates are rounded to 3 decimals (about 110 m).</summary>
    public const int LocationDecimals = 3;

    public GeoPoint? Location =>
        Latitude is { } lat && Longitude is { } lon ? new GeoPoint(lat, lon) : null;

    public bool HasAddress => !string.IsNullOrWhiteSpace(City) && BrazilianStates.IsValid(State);

    public const int DescriptionMaxLength = 2000;

    /// <summary>Upper limit for the hourly price, only to catch typing mistakes (e.g. 15000 instead of 150).</summary>
    public const decimal BasePriceMax = 10_000m;

    /// <summary>
    /// Story 2: the profile only shows up in the search once it has an address, an hourly price
    /// and at least one skill.
    /// </summary>
    public bool IsComplete => HasAddress && BasePrice > 0 && Skills.Count > 0;

    public ICollection<Skill> Skills { get; private set; } = [];
    public ICollection<AvailableDate> AvailableDates { get; private set; } = [];

    private ProfessionalProfile() { } // EF Core

    public static ProfessionalProfile CreateFor(User user) =>
        new() { UserId = user.Id, User = user, UpdatedAt = DateTime.UtcNow };

    /// <summary>
    /// Sets city, UF and optional neighbourhood. If the address really changed (case-insensitive),
    /// the stored location is cleared so it is never stale; geocode again afterwards
    /// (<c>IProfileLocationService</c>). Returns whether the address changed.
    /// </summary>
    public bool UpdateAddress(string city, string state, string? neighborhood)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(city);
        if (!BrazilianStates.IsValid(state))
            throw new ArgumentException($"'{state}' is not a valid Brazilian state (UF).", nameof(state));

        city = city.Trim();
        state = state.Trim().ToUpperInvariant();
        neighborhood = string.IsNullOrWhiteSpace(neighborhood) ? null : neighborhood.Trim();

        var changed =
            !string.Equals(City, city, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(State, state, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(Neighborhood, neighborhood, StringComparison.OrdinalIgnoreCase);

        City = city;
        State = state;
        Neighborhood = neighborhood;

        if (changed)
            ClearLocation();
        else
            Touch();

        return changed;
    }

    /// <summary>Sets or clears (null/blank) the profile picture.</summary>
    public void SetPhotoUrl(string? url)
    {
        url = string.IsNullOrWhiteSpace(url) ? null : url.Trim();
        if (url is not null && !IsValidPhotoUrl(url))
            throw new ArgumentException($"'{url}' is not a site-relative path or an https URL.", nameof(url));

        PhotoUrl = url;
        Touch();
    }

    private static bool IsValidPhotoUrl(string url) =>
        url.Length <= PhotoUrlMaxLength &&
        ((url.StartsWith('/') && !url.StartsWith("//", StringComparison.Ordinal)) ||
         (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps));

    /// <summary>Sets the description (required) and the hourly price.</summary>
    public void UpdateDetails(string description, decimal basePrice)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        description = description.Trim();
        if (description.Length > DescriptionMaxLength)
            throw new ArgumentException($"Description must have at most {DescriptionMaxLength} characters.", nameof(description));
        if (basePrice <= 0 || basePrice > BasePriceMax)
            throw new ArgumentOutOfRangeException(nameof(basePrice), basePrice, $"Base price must be greater than 0 and at most {BasePriceMax}.");

        Description = description;
        BasePrice = basePrice;
        Touch();
    }

    /// <summary>
    /// Replaces the skill list. Only the difference is applied (removes what left, adds what is new),
    /// so EF Core touches only the rows that really changed in professional_skills.
    /// </summary>
    public void SetSkills(IReadOnlyCollection<Skill> skills)
    {
        ArgumentNullException.ThrowIfNull(skills);
        if (skills.Count == 0)
            throw new ArgumentException("A professional needs at least one skill.", nameof(skills));

        var newIds = skills.Select(s => s.Id).ToHashSet();

        foreach (var removed in Skills.Where(s => !newIds.Contains(s.Id)).ToList())
            Skills.Remove(removed);

        var currentIds = Skills.Select(s => s.Id).ToHashSet();
        foreach (var added in skills.Where(s => currentIds.Add(s.Id)))
            Skills.Add(added);

        Touch();
    }

    public void SetLocation(GeoPoint point)
    {
        var rounded = point.Round(LocationDecimals);
        Latitude = rounded.Latitude;
        Longitude = rounded.Longitude;
        Touch();
    }

    public void ClearLocation()
    {
        Latitude = null;
        Longitude = null;
        Touch();
    }

    /// <summary>Adds a free day (all periods by default). An existing day is returned unchanged.</summary>
    public AvailableDate AddAvailableDate(DateOnly date, DayPeriods periods = DayPeriods.All)
    {
        var existing = AvailableDates.FirstOrDefault(d => d.Date == date);
        if (existing is not null)
            return existing;

        var available = new AvailableDate(Id, date, periods);
        AvailableDates.Add(available);
        Touch();
        return available;
    }

    /// <summary>
    /// Puts the day in the agenda with these periods, or changes the periods if the day is already there.
    /// A booked day cannot change.
    /// </summary>
    public AvailableDate SetAvailableDate(DateOnly date, DayPeriods periods)
    {
        var existing = FindAvailableDate(date);
        if (existing is null)
            return AddAvailableDate(date, periods);

        if (existing.IsBooked)
            throw new InvalidOperationException($"Date {date} is booked and cannot change.");

        existing.SetPeriods(periods);
        Touch();
        return existing;
    }

    /// <summary>Removes a free day. Returns false if the day was not in the agenda. A booked day cannot be removed.</summary>
    public bool RemoveAvailableDate(DateOnly date)
    {
        var existing = FindAvailableDate(date);
        if (existing is null)
            return false;

        if (existing.IsBooked)
            throw new InvalidOperationException($"Date {date} is booked and cannot be removed.");

        AvailableDates.Remove(existing);
        Touch();
        return true;
    }

    /// <summary>The day in the agenda, or null.</summary>
    public AvailableDate? FindAvailableDate(DateOnly date) =>
        AvailableDates.FirstOrDefault(d => d.Date == date);

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}
