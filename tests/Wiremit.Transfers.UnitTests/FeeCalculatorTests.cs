using Wiremit.Transfers.Core;

namespace Wiremit.Transfers.UnitTests;

public class FeeCalculatorTests
{
    // The expected results given in the brief.
    [Theory]
    [InlineData("10.00", "2.00")]
    [InlineData("50.00", "2.00")]
    [InlineData("66.67", "2.00")]
    [InlineData("100.00", "3.00")]
    [InlineData("1000.00", "30.00")]
    public void Fee_matches_the_expected_results_in_the_brief(string amount, string expectedFee)
    {
        Assert.Equal(decimal.Parse(expectedFee), FeeCalculator.CalculateFee(decimal.Parse(amount)));
    }

    // The fee is 3% of the amount, but never less than 2.00.
    [Theory]
    [InlineData("10.00")]   // 3% = 0.30
    [InlineData("66.66")]   // 3% = 1.9998, the largest amount still on the minimum
    public void Minimum_fee_of_2_is_applied_when_three_percent_is_lower(string amount)
    {
        Assert.Equal(2.00m, FeeCalculator.CalculateFee(decimal.Parse(amount)));
    }

    // Fees are rounded to the nearest cent (2 decimal places).
    [Theory]
    [InlineData("66.83", "2.00")]   // 2.0049 rounds down
    [InlineData("66.84", "2.01")]   // 2.0052 rounds up: the first fee above the minimum
    [InlineData("123.45", "3.70")]  // 3.7035 keeps its cents
    [InlineData("999.99", "30.00")] // 29.9997 rounds up
    public void Fee_is_rounded_to_the_nearest_cent(string amount, string expectedFee)
    {
        Assert.Equal(decimal.Parse(expectedFee), FeeCalculator.CalculateFee(decimal.Parse(amount)));
    }

    // When the fee lands exactly on half a cent, it rounds up.
    [Theory]
    [InlineData("75.50", "2.27")]   // 2.265
    [InlineData("108.50", "3.26")]  // 3.255
    [InlineData("91.50", "2.75")]   // 2.745
    public void Half_a_cent_rounds_up(string amount, string expectedFee)
    {
        Assert.Equal(decimal.Parse(expectedFee), FeeCalculator.CalculateFee(decimal.Parse(amount)));
    }

    // Only amounts from 10.00 to 1000.00 can be charged a fee.
    [Theory]
    [InlineData("9.99")]
    [InlineData("1000.01")]
    [InlineData("0")]
    [InlineData("-50.00")]
    public void Amounts_outside_10_to_1000_are_rejected(string amount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FeeCalculator.CalculateFee(decimal.Parse(amount)));
    }

    // The customer pays the amount plus the fee.
    [Theory]
    [InlineData("100.00", "103.00")]
    [InlineData("10.00", "12.00")]
    [InlineData("1000.00", "1030.00")]
    public void Total_is_amount_plus_fee(string amount, string expectedTotal)
    {
        Assert.Equal(decimal.Parse(expectedTotal), FeeCalculator.CalculateTotal(decimal.Parse(amount)));
    }
}