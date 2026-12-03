using ChefExpress.Domain.Orders;
using ChefExpress.Infrastructure.Orders;

namespace ChefExpress.UnitTests.Infrastructure;

public sealed class ServiceFeeOptionsTests
{
    [Fact]
    public void Defaults_are_the_readme_example()
    {
        Assert.Equal(new ServiceFeeRule(0.05m, 10m, 0.05m, 5m), new ServiceFeeOptions().ToRule());
    }

    [Fact]
    public void Invalid_numbers_stop_the_start_with_a_clear_message()
    {
        // 5 instead of 0.05: someone typed the percentage as a whole number.
        var options = new ServiceFeeOptions { ClientPercent = 5m };

        var error = Assert.Throws<InvalidOperationException>(options.ToRule);
        Assert.Contains("ServiceFee", error.Message);
        Assert.Contains("ClientPercent", error.Message);
    }
}
