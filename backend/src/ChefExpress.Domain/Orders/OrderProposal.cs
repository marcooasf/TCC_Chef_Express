using ChefExpress.Domain.Common;

namespace ChefExpress.Domain.Orders;

/// <summary>
/// A proposal of the professional (task 13). An order may have several: the client rejects one and the
/// professional sends another. Created by <see cref="Order.SendProposal"/>.
/// </summary>
public sealed class OrderProposal : Entity
{
    public const decimal MinHours = 0.5m;
    public const decimal MaxHours = 24m;
    public const int IngredientsMaxLength = 2000;
    /// <summary>Upper limit for the ingredients cost, only to catch typing mistakes.</summary>
    public const decimal IngredientsCostMax = 50_000m;

    public Guid OrderId { get; private set; }
    /// <summary>Working hours, in half hours (4 or 4.5).</summary>
    public decimal Hours { get; private set; }
    /// <summary>What is included (ingredients and tools, when the professional brings them).</summary>
    public string Ingredients { get; private set; } = null!;
    /// <summary>The professional's hourly rate used in this proposal (starts as the profile's, may be adjusted).</summary>
    public decimal HourlyRate { get; private set; }
    /// <summary>Cost of the ingredients the professional buys ("Leva tudo"); 0 when the client provides them.</summary>
    public decimal IngredientsCost { get; private set; }
    /// <summary>Hours × hourly rate + ingredients cost (<see cref="PriceFor"/>). The fees apply to this value.</summary>
    public decimal ServicePrice { get; private set; }
    public decimal ClientFee { get; private set; }
    public decimal ProfessionalFee { get; private set; }
    public decimal ClientFeePercent { get; private set; }
    public decimal ClientFeeMinimum { get; private set; }
    public decimal ProfessionalFeePercent { get; private set; }
    public decimal ProfessionalFeeMinimum { get; private set; }
    public ProposalStatus Status { get; private set; }
    public DateTime SentAt { get; private set; }
    public DateTime? RespondedAt { get; private set; }

    /// <summary>What the client pays: the service plus the client's fee.</summary>
    public decimal ClientTotal => ServicePrice + ClientFee;

    /// <summary>What the professional receives: the service minus the professional's fee.</summary>
    public decimal ProfessionalNet => ServicePrice - ProfessionalFee;

    /// <summary>The service price of a proposal: the hours of work plus the ingredients, rounded to cents.</summary>
    public static decimal PriceFor(decimal hours, decimal hourlyRate, decimal ingredientsCost) =>
        Math.Round(hours * hourlyRate + ingredientsCost, 2, MidpointRounding.AwayFromZero);

    private OrderProposal() { } // EF Core

    internal OrderProposal(
        Guid orderId, decimal hours, decimal hourlyRate, string ingredients, decimal ingredientsCost, ProposalFees fees)
    {
        if (hours < MinHours || hours > MaxHours || hours * 2 != decimal.Truncate(hours * 2))
            throw new ArgumentOutOfRangeException(nameof(hours), hours, $"Between {MinHours} and {MaxHours} hours, in half hours.");
        if (hourlyRate <= 0)
            throw new ArgumentOutOfRangeException(nameof(hourlyRate), hourlyRate, "The hourly rate must be greater than 0.");
        if (ingredientsCost < 0 || ingredientsCost > IngredientsCostMax)
            throw new ArgumentOutOfRangeException(nameof(ingredientsCost), ingredientsCost,
                $"The ingredients cost goes from 0 to {IngredientsCostMax}.");
        var servicePrice = PriceFor(hours, hourlyRate, ingredientsCost);
        ArgumentException.ThrowIfNullOrWhiteSpace(ingredients);
        ingredients = ingredients.Trim();
        if (ingredients.Length > IngredientsMaxLength)
            throw new ArgumentException($"At most {IngredientsMaxLength} characters.", nameof(ingredients));
        ArgumentNullException.ThrowIfNull(fees);
        if (fees.ClientFee < 0 || fees.ProfessionalFee < 0 || fees.ProfessionalFee > servicePrice)
            throw new ArgumentException("Fees cannot be negative, and the professional's fee cannot exceed the price.", nameof(fees));

        OrderId = orderId;
        Hours = hours;
        HourlyRate = hourlyRate;
        Ingredients = ingredients;
        IngredientsCost = ingredientsCost;
        ServicePrice = servicePrice;
        ClientFee = fees.ClientFee;
        ProfessionalFee = fees.ProfessionalFee;
        ClientFeePercent = fees.ClientFeePercent;
        ClientFeeMinimum = fees.ClientFeeMinimum;
        ProfessionalFeePercent = fees.ProfessionalFeePercent;
        ProfessionalFeeMinimum = fees.ProfessionalFeeMinimum;
        Status = ProposalStatus.Pending;
        SentAt = DateTime.UtcNow;
    }

    internal void Accept() => Respond(ProposalStatus.Accepted);

    internal void Reject() => Respond(ProposalStatus.Rejected);

    internal void Close() => Respond(ProposalStatus.Closed);

    private void Respond(ProposalStatus status)
    {
        if (Status != ProposalStatus.Pending)
            throw new InvalidOperationException($"The proposal is already {Status}.");
        Status = status;
        RespondedAt = DateTime.UtcNow;
    }
}
