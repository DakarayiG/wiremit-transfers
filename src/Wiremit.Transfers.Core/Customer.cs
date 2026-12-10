namespace Wiremit.Transfers.Core;

/// <summary>One row of the customers table.</summary>
public sealed class Customer
{
    public long Id { get; init; }
    public string FullName { get; init; } = "";
    public string Email { get; init; } = "";
}

/// <summary>One row of the recipients table.</summary>
public sealed class Recipient
{
    public long Id { get; init; }
    public long CustomerId { get; init; }
    public string FullName { get; init; } = "";
}