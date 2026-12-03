using ChefExpress.Domain.Orders;

namespace ChefExpress.Infrastructure.Orders;

/// <summary>
/// The 4 numbers of the service fee ("ServiceFee" section; README, "Taxa de serviço").
/// Percentages are fractions (0.05 = 5%). Defaults are the README example.
/// </summary>
public sealed class ServiceFeeOptions
{
    public const string SectionName = "ServiceFee";

    public decimal ClientPercent { get; init; } = 0.05m;
    public decimal ClientMinimum { get; init; } = 10m;
    public decimal ProfessionalPercent { get; init; } = 0.05m;
    public decimal ProfessionalMinimum { get; init; } = 5m;

    /// <summary>The rule, or an error at startup when a number is invalid.</summary>
    public ServiceFeeRule ToRule()
    {
        var rule = new ServiceFeeRule(ClientPercent, ClientMinimum, ProfessionalPercent, ProfessionalMinimum);
        var problems = rule.Problems();
        if (problems.Count > 0)
            throw new InvalidOperationException($"'{SectionName}' is invalid: {string.Join(" ", problems)}");
        return rule;
    }
}
