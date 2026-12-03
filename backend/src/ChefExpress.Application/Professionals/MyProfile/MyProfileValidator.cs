using ChefExpress.Domain.Geography;
using ChefExpress.Domain.Professionals;

namespace ChefExpress.Application.Professionals.MyProfile;


internal static class MyProfileValidator
{
    public const int CityMaxLength = 100;
    public const int NeighborhoodMaxLength = 100;

    public static Dictionary<string, string[]> Validate(UpdateMyProfileRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        var description = request.Description?.Trim();
        if (string.IsNullOrEmpty(description))
            errors["description"] = ["Conte um pouco sobre você e o seu trabalho."];
        else if (description.Length > ProfessionalProfile.DescriptionMaxLength)
            errors["description"] = [$"A descrição deve ter no máximo {ProfessionalProfile.DescriptionMaxLength} caracteres."];

        if (request.BasePrice is not { } price)
            errors["basePrice"] = ["Informe o valor da hora."];
        else if (price <= 0)
            errors["basePrice"] = ["O valor da hora deve ser maior que zero."];
        else if (price > ProfessionalProfile.BasePriceMax)
            errors["basePrice"] = [$"O valor da hora deve ser no máximo R$ {ProfessionalProfile.BasePriceMax:0}."];
        else if (decimal.Round(price, 2) != price)
            errors["basePrice"] = ["Use no máximo duas casas decimais (centavos)."];

        var city = request.City?.Trim();
        if (string.IsNullOrEmpty(city))
            errors["city"] = ["Informe a cidade onde você atende."];
        else if (city.Length > CityMaxLength)
            errors["city"] = [$"A cidade deve ter no máximo {CityMaxLength} caracteres."];

        if (!BrazilianStates.IsValid(request.State?.Trim().ToUpperInvariant() ?? string.Empty))
            errors["state"] = ["Escolha a UF (por exemplo, SP)."];

        if (request.Neighborhood?.Trim() is { Length: > NeighborhoodMaxLength })
            errors["neighborhood"] = [$"O bairro deve ter no máximo {NeighborhoodMaxLength} caracteres."];

        if (request.SkillIds is not { Count: > 0 })
            errors["skillIds"] = ["Escolha pelo menos uma especialidade."];
        else if (request.SkillIds.Any(id => id <= 0))
            errors["skillIds"] = ["Especialidade inválida."];

        return errors;
    }
}
