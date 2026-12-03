namespace ChefExpress.Domain.Orders;

/// <summary>
/// Service fee (README, "Taxa de serviço"): each side pays max(minimum, percent x service price).
/// The client pays theirs on top of the price; the professional's is taken from what they receive.
/// Percentages are fractions (0.05 = 5%). The numbers come from configuration ("ServiceFee").
/// </summary>
public sealed record ServiceFeeRule(
    decimal ClientPercent,
    decimal ClientMinimum,
    decimal ProfessionalPercent,
    decimal ProfessionalMinimum)
{
    /// <summary>Fees for this price, and the rule used, to be kept in the proposal.</summary>
    public ProposalFees Calculate(decimal servicePrice) => new(
        Fee(servicePrice, ClientPercent, ClientMinimum),
        Fee(servicePrice, ProfessionalPercent, ProfessionalMinimum),
        ClientPercent, ClientMinimum, ProfessionalPercent, ProfessionalMinimum);

    /// <summary>Problems with the numbers, or an empty list when they are fine.</summary>
    public IReadOnlyList<string> Problems()
    {
        var problems = new List<string>();
        if (ClientPercent is < 0 or > 1)
            problems.Add("ClientPercent must be between 0 and 1 (0.05 = 5%).");
        if (ProfessionalPercent is < 0 or > 1)
            problems.Add("ProfessionalPercent must be between 0 and 1 (0.05 = 5%).");
        if (ClientMinimum < 0)
            problems.Add("ClientMinimum cannot be negative.");
        if (ProfessionalMinimum < 0)
            problems.Add("ProfessionalMinimum cannot be negative.");
        return problems;
    }

    // Cents rounded half up (0.005 becomes 0.01), as people do by hand.
    private static decimal Fee(decimal price, decimal percent, decimal minimum) =>
        Math.Max(minimum, Math.Round(price * percent, 2, MidpointRounding.AwayFromZero));
}
