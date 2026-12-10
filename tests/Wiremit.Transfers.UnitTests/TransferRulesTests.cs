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

        // Statuses are matched regardless of capital letters or surrounding spaces.
    [Theory]
    [InlineData("pending", "PENDING")]
    [InlineData(" Paid ", "PAID")]
    [InlineData("CANCELLED", "CANCELLED")]
    public void Status_parsing_ignores_case_and_spaces(string input, string expected)
    {
        Assert.True(TransferStatus.TryParse(input, out var status));
        Assert.Equal(expected, status);
    }

    // Anything that is not one of the four statuses is refused.
    [Theory]
    [InlineData("DONE")]
    [InlineData("")]
    [InlineData(null)]
    public void Unknown_statuses_are_rejected(string? input)
    {
        Assert.False(TransferStatus.TryParse(input, out _));
    }
}

