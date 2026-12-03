using System.Globalization;

using ChefExpress.Application.Professionals.MyAgenda;
using ChefExpress.Domain.Orders;
using ChefExpress.Domain.Professionals;

namespace ChefExpress.Application.Orders;

/// <summary>Checks the order forms with Portuguese messages; keys match the JSON field names. Same rules as the Domain.</summary>
internal static class OrderValidator
{
    public static Dictionary<string, string[]> ValidateReview(ReviewRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.Rating is not (>= OrderReview.MinRating and <= OrderReview.MaxRating))
            errors["rating"] = [$"Dê uma nota de {OrderReview.MinRating} a {OrderReview.MaxRating}."];
        if (request.Comment is { } comment && comment.Trim().Length > OrderReview.CommentMaxLength)
            errors["comment"] = [$"O comentário deve ter no máximo {OrderReview.CommentMaxLength} caracteres."];
        return errors;
    }
    /// <summary>Upper limit of a proposal's price, only to catch typing mistakes (fits the decimal(10,2) column).</summary>
    public const decimal ServicePriceMax = 1_000_000m;

    public static Dictionary<string, string[]> ValidateCreate(CreateOrderRequest request, DateOnly today)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.ProfessionalId is not { } id || id == Guid.Empty)
            errors["professionalId"] = ["Escolha o profissional."];

        // Same window as the agenda: from today up to 6 months ahead.
        var lastDay = today.AddMonths(MyAgendaValidator.MaxMonthsAhead);
        if (request.Date is not { } date)
            errors["date"] = ["Escolha o dia."];
        else if (date < today)
            errors["date"] = ["Essa data já passou. Escolha um dia de hoje em diante."];
        else if (date > lastDay)
            errors["date"] = [$"Escolha um dia até {lastDay.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}."];

        if (request.Period is not (DayPeriods.Morning or DayPeriods.Afternoon or DayPeriods.Evening))
            errors["period"] = ["Escolha o período (manhã, tarde ou noite)."];
        if (request.ServiceType is not { } type || !Enum.IsDefined(type))
            errors["serviceType"] = ["Escolha o tipo de serviço."];
        if (request.ServiceMode is not { } mode || !Enum.IsDefined(mode))
            errors["serviceMode"] = ["Escolha a modalidade."];

        if (request.GuestCount is not { } guests)
            errors["guestCount"] = ["Informe quantas pessoas."];
        else if (guests is < 1 or > Order.MaxGuests)
            errors["guestCount"] = [$"O número de pessoas deve ser de 1 a {Order.MaxGuests}."];

        var description = request.Description?.Trim();
        if (string.IsNullOrEmpty(description))
            errors["description"] = ["Conte o que você precisa: o tipo de comida, restrições e detalhes do evento."];
        else if (description.Length > Order.DescriptionMaxLength)
            errors["description"] = [$"A descrição deve ter no máximo {Order.DescriptionMaxLength} caracteres."];

        return errors;
    }

    public static Dictionary<string, string[]> ValidateProposal(SendProposalRequest request, ServiceFeeRule fees)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.Hours is not { } hours)
            errors["hours"] = ["Informe as horas de trabalho."];
        else if (hours < OrderProposal.MinHours || hours > OrderProposal.MaxHours || hours * 2 != decimal.Truncate(hours * 2))
            errors["hours"] = ["As horas devem ser de 0,5 a 24, em meias horas (por exemplo, 4 ou 4,5)."];

        var ingredients = request.Ingredients?.Trim();
        if (string.IsNullOrEmpty(ingredients))
            errors["ingredients"] = ["Conte o que está incluído (ingredientes e utensílios)."];
        else if (ingredients.Length > OrderProposal.IngredientsMaxLength)
            errors["ingredients"] = [$"O texto deve ter no máximo {OrderProposal.IngredientsMaxLength} caracteres."];

        // Price = hours × hourly rate + ingredients cost (OrderProposal.PriceFor).
        if (request.HourlyRate is not { } rate)
            errors["hourlyRate"] = ["Informe o valor da hora."];
        else if (rate <= 0 || rate > ProfessionalProfile.BasePriceMax)
            errors["hourlyRate"] = [$"O valor da hora deve ser maior que zero e no máximo {Money(ProfessionalProfile.BasePriceMax)}."];
        else if (decimal.Round(rate, 2) != rate)
            errors["hourlyRate"] = ["Use no máximo duas casas decimais (centavos)."];

        var ingredientsCost = request.IngredientsCost ?? 0;
        if (ingredientsCost < 0 || ingredientsCost > OrderProposal.IngredientsCostMax)
            errors["ingredientsCost"] =
                [$"O custo dos ingredientes deve ser de R$ 0 a {Money(OrderProposal.IngredientsCostMax)}."];
        else if (decimal.Round(ingredientsCost, 2) != ingredientsCost)
            errors["ingredientsCost"] = ["Use no máximo duas casas decimais (centavos)."];

        // Decision of the group: the price must be above the professional's minimum fee, so they always receive something.
        if (errors.Count == 0)
        {
            var price = OrderProposal.PriceFor(request.Hours!.Value, request.HourlyRate!.Value, ingredientsCost);
            if (price <= fees.ProfessionalMinimum)
                errors["hourlyRate"] =
                    [$"O valor do serviço deve ser maior que a taxa mínima do profissional ({Money(fees.ProfessionalMinimum)})."];
            else if (price > ServicePriceMax)
                errors["hourlyRate"] = [$"O valor do serviço deve ser no máximo {Money(ServicePriceMax)}."];
        }

        return errors;
    }

    public static Dictionary<string, string[]> ValidateMessage(SendMessageRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        var text = request.Text?.Trim();
        if (string.IsNullOrEmpty(text))
            errors["text"] = ["Escreva uma mensagem."];
        else if (text.Length > OrderMessage.TextMaxLength)
            errors["text"] = [$"A mensagem deve ter no máximo {OrderMessage.TextMaxLength} caracteres."];
        return errors;
    }

    public static Dictionary<string, string[]> ValidateClose(CloseOrderRequest? request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request?.Reason?.Trim() is { Length: > Order.CloseReasonMaxLength })
            errors["reason"] = [$"O motivo deve ter no máximo {Order.CloseReasonMaxLength} caracteres."];
        return errors;
    }

    /// <summary>"R$ 1.000.000,00", the same on any server (no culture data needed).</summary>
    private static string Money(decimal value) =>
        "R$ " + value.ToString("#,##0.00", CultureInfo.InvariantCulture).Replace(',', ' ').Replace('.', ',').Replace(' ', '.');
}
