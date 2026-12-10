namespace Wiremit.Transfers.Core;

/// <summary>Business rules for a transfer amount (USD).</summary>
public static class TransferRules
{
    public const decimal MinimumAmount = 10.00m;
    public const decimal MaximumAmount = 1000.00m;

    public static bool IsAmountInRange(decimal amount) =>
        amount >= MinimumAmount && amount <= MaximumAmount;

    /// <summary>True when the amount has no fractions of a cent, e.g. 10.5 or 10.50 but not 10.505.</summary>
    public static bool HasAtMostTwoDecimalPlaces(decimal amount) =>
        decimal.Round(amount, 2) == amount;

    /// <summary>Returns an error message, or null when the amount is acceptable.</summary>
    public static string? ValidateAmount(decimal amount)
    {
        if (!HasAtMostTwoDecimalPlaces(amount))
            return "Amount can have at most 2 decimal places.";

        if (!IsAmountInRange(amount))
            return $"Amount must be between {MinimumAmount:0.00} and {MaximumAmount:0.00} USD.";

        return null;
    }
}