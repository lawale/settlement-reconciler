namespace SettlementReconciler.Parsers;

/// <summary>
/// Metadata about a settlement file that provides context for parsing and validation.
/// </summary>
public sealed class SettlementFileMetadata
{
    /// <summary>
    /// The payment provider that generated the file (e.g. "Paystack", "Stripe").
    /// </summary>
    public required string Provider { get; init; }

    /// <summary>
    /// The type or format identifier for the file (e.g. "settlement", "payout", "transaction_export").
    /// </summary>
    public required string FileType { get; init; }

    /// <summary>
    /// The expected settlement date for records in this file.
    /// </summary>
    public required DateOnly ExpectedDate { get; init; }

    /// <summary>
    /// The expected ISO 4217 currency code for records in this file (e.g. "NGN", "USD").
    /// </summary>
    public required string ExpectedCurrency { get; init; }
}
