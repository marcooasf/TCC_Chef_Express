using ChefExpress.Domain.Geography;
using ChefExpress.Domain.Professionals;

namespace ChefExpress.Application.Professionals.Search;

/// <summary>Checks the search filters. Keys match the query-string names (camelCase).</summary>
internal static class ProfessionalSearchValidator
{
    public const int DefaultPageSize = 12;
    public const int MaxPageSize = 50;
    public const double DefaultRadiusKm = 30;
    public const double MaxRadiusKm = 300;
    public const int CityMaxLength = 100;

    public static (ProfessionalSearchCriteria? Criteria, Dictionary<string, string[]> Errors) Validate(
        ProfessionalSearchRequest request, DateOnly today)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.SkillId is <= 0)
            errors["skillId"] = ["Habilidade inválida."];

        if (request.Date is { } date && date < today)
            errors["date"] = ["Escolha uma data de hoje em diante."];

        if (request.Period is { } period && !period.IsValid())
            errors["period"] = ["Período inválido. Use Morning, Afternoon ou Evening."];

        if (request.MaxPrice is <= 0)
            errors["maxPrice"] = ["O preço máximo deve ser maior que zero."];

        var state = string.IsNullOrWhiteSpace(request.State) ? null : request.State.Trim().ToUpperInvariant();
        if (state is not null && !BrazilianStates.IsValid(state))
            errors["state"] = ["UF inválida."];

        var city = string.IsNullOrWhiteSpace(request.City) ? null : request.City.Trim();
        if (city is { Length: > CityMaxLength })
            errors["city"] = [$"A cidade deve ter no máximo {CityMaxLength} caracteres."];

        GeoPoint? origin = null;
        switch (request.Latitude, request.Longitude)
        {
            case (null, null):
                if (request.RadiusKm is not null)
                    errors["radiusKm"] = ["O raio só vale junto com a sua localização (latitude e longitude)."];
                break;
            case ({ } lat, { } lon) when lat is >= -90 and <= 90 && lon is >= -180 and <= 180:
                origin = new GeoPoint(lat, lon);
                break;
            case (null, _) or (_, null):
                errors["latitude"] = ["Informe latitude e longitude juntas."];
                break;
            default:
                errors["latitude"] = ["Coordenadas inválidas."];
                break;
        }

        if (request.RadiusKm is { } radius && (radius <= 0 || radius > MaxRadiusKm))
            errors["radiusKm"] = [$"O raio deve ser maior que 0 e no máximo {MaxRadiusKm:0} km."];

        if (request.Page is < 1)
            errors["page"] = ["A página começa em 1."];
        if (request.PageSize is < 1 or > MaxPageSize)
            errors["pageSize"] = [$"Mostre de 1 a {MaxPageSize} resultados por página."];

        if (errors.Count > 0)
            return (null, errors);

        return (new ProfessionalSearchCriteria(
            today,
            request.SkillId,
            request.Date,
            request.Period,
            request.MaxPrice,
            state,
            city,
            origin,
            request.RadiusKm ?? DefaultRadiusKm,
            request.Page ?? 1,
            request.PageSize ?? DefaultPageSize), errors);
    }
}
