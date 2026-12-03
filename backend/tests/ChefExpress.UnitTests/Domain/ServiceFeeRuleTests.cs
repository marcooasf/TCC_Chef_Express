using ChefExpress.Domain.Orders;

namespace ChefExpress.UnitTests.Domain;

public sealed class ServiceFeeRuleTests
{
    // The README example: client 5% with a R$ 10 minimum, professional 5% with a R$ 5 minimum.
    private static readonly ServiceFeeRule Rule = new(0.05m, 10m, 0.05m, 5m);

    [Theory]
    [InlineData(120, 10, 6)]      // marmitas: 5% of 120 is 6, so the client pays the R$ 10 minimum
    [InlineData(400, 20, 20)]     // jantar
    [InlineData(8000, 400, 400)]  // casamento
    [InlineData(60, 10, 5)]       // both minimums
    [InlineData(150.30, 10, 7.52)] // 7.515 rounds half up to 7.52
    public void Each_side_pays_the_larger_of_the_minimum_and_the_percentage(decimal price, decimal client, decimal professional)
    {
        var fees = Rule.Calculate(price);

        Assert.Equal((client, professional), (fees.ClientFee, fees.ProfessionalFee));
    }

    [Fact]
    public void The_rule_used_is_kept_with_the_fees()
    {
        var fees = Rule.Calculate(400m);

        Assert.Equal((0.05m, 10m, 0.05m, 5m),
            (fees.ClientFeePercent, fees.ClientFeeMinimum, fees.ProfessionalFeePercent, fees.ProfessionalFeeMinimum));
    }

    [Fact]
    public void Invalid_numbers_are_reported()
    {
        Assert.Empty(Rule.Problems());
        Assert.Equal(4, new ServiceFeeRule(5m, -1m, -0.1m, -5m).Problems().Count);
    }
}
