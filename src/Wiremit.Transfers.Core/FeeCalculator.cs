namespace Wiremit.Transfers.Core;

/// <summary>
/// Wiremit's transfer fee: 3% of the amount, never less than USD 2.00.
/// The customer pays amount + fee.
/// </summary>
public static class FeeCalculator
{
    public const decimal FeeRate = 0.03m;      // 3%, written as a fraction (the original bug used 0.3)
    public const decimal MinimumFee = 2.00m;

    public static decimal CalculateFee(decimal amount)
    {
        if (!TransferRules.IsAmountInRange(amount))
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount,
                $"Amount must be between {TransferRules.MinimumAmount} and {TransferRules.MaximumAmount}.");
        }

        // Round to cents first, then apply the minimum, so the minimum is always exactly 2.00.
        // AwayFromZero makes 2.265 become 2.27. Math.Round's default (banker's rounding) would give 2.26.
        var percentageFee = Math.Round(amount * FeeRate, 2, MidpointRounding.AwayFromZero);

        return Math.Max(percentageFee, MinimumFee);
    }

    public static decimal CalculateTotal(decimal amount) => amount + CalculateFee(amount);
}