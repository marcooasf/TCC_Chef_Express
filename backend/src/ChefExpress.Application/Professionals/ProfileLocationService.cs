using ChefExpress.Application.Abstractions.Geocoding;
using ChefExpress.Application.Common;
using ChefExpress.Domain.Professionals;

namespace ChefExpress.Application.Professionals;

internal sealed class ProfileLocationService(IGeocodingService geocoding) : IProfileLocationService
{
    public async Task<Result<GeocodedPlace>> RefreshLocationAsync(
        ProfessionalProfile profile, CancellationToken cancellationToken = default)
    {
        if (!profile.HasAddress)
        {
            profile.ClearLocation();
            return GeocodingErrors.MissingAddress;
        }

        var result = await geocoding.GeocodeAsync(
            new AddressQuery(profile.City, profile.State, profile.Neighborhood), cancellationToken);

        if (result.IsSuccess)
            profile.SetLocation(result.Value.Point);
        else
            profile.ClearLocation();

        return result;
    }
}
