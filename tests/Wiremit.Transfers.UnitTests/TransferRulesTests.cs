using Wiremit.Transfers.Core;

namespace Wiremit.Transfers.UnitTests;

public class TransferRulesTests
{
    [Theory]
    [InlineData("10.00")]     // lower limit is included
    [InlineData("10.5")]
    [InlineData("1000.00")]   // upper limit is included
    public void Valid_amounts_have_no_error(string amount)
    {
        Assert.Null(TransferRules.ValidateAmount(decimal.Parse(amount)));
    }

    [Theory]
    [InlineData("9.99")]
    [InlineData("1000.01")]
    [InlineData("0")]
    [InlineData("-10")]
    public void Amounts_outside_the_range_are_rejected(string amount)
    {
        Assert.Contains("between 10.00 and 1000.00", TransferRules.ValidateAmount(decimal.Parse(amount)));
    }

    [Theory]
    [InlineData("10.005")]
    [InlineData("99.999")]
    public void Fractions_of_a_cent_are_rejected(string amount)
    {
        Assert.Contains("2 decimal places", TransferRules.ValidateAmount(decimal.Parse(amount)));
    }
}