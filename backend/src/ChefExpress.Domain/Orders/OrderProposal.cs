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

    public Guid OrderId { get; private set; }
    /// <summary>Working hours, in half hours (4 or 4.5).</summary>
    public decimal Hours { get; private set; }
    /// <summary>What is included (ingredients and tools, when the professional brings them).</summary>
    public string Ingredients { get; private set; } = null!;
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

    private OrderProposal() { } // EF Core

    internal OrderProposal(Guid orderId, decimal hours, string ingredients, decimal servicePrice, ProposalFees fees)
    {
        if (hours < MinHours || hours > MaxHours || hours * 2 != decimal.Truncate(hours * 2))
            throw new ArgumentOutOfRangeException(nameof(hours), hours, $"Between {MinHours} and {MaxHours} hours, in half hours.");
        if (servicePrice <= 0)
            throw new ArgumentOutOfRangeException(nameof(servicePrice), servicePrice, "The price must be greater than 0.");
        ArgumentException.ThrowIfNullOrWhiteSpace(ingredients);
        ingredients = ingredients.Trim();
        if (ingredients.Length > IngredientsMaxLength)
            throw new ArgumentException($"At most {IngredientsMaxLength} characters.", nameof(ingredients));
        ArgumentNullException.ThrowIfNull(fees);
        if (fees.ClientFee < 0 || fees.ProfessionalFee < 0 || fees.ProfessionalFee > servicePrice)
            throw new ArgumentException("Fees cannot be negative, and the professional's fee cannot exceed the price.", nameof(fees));

        OrderId = orderId;
        Hours = hours;
        Ingredients = ingredients;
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
