namespace Wiremit.Transfers.Core;

/// <summary>
/// The four statuses a transfer can have. Stored as text in the database,
/// where a CHECK constraint allows only these values.
/// </summary>
public static class TransferStatus
{
    public const string Pending = "PENDING";
    public const string Paid = "PAID";
    public const string Failed = "FAILED";
    public const string Cancelled = "CANCELLED";

    public static readonly IReadOnlyList<string> All = [Pending, Paid, Failed, Cancelled];

    /// <summary>Case-insensitive parse: "pending" becomes "PENDING". Returns false for unknown values.</summary>
    public static bool TryParse(string? value, out string status)
    {
        status = value?.Trim().ToUpperInvariant() ?? "";
        return All.Contains(status);
    }
}