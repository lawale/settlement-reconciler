namespace SettlementReconciler.Core;

/// <summary>
/// A normalised transaction record that can originate from any source (internal, gateway, or settlement).
/// All provider-specific data should be mapped into this common shape before reconciliation.
/// </summary>
public sealed class ReconciliationRecord
{
    /// <summary>Primary transaction identifier in the source system.</summary>
    public required string TransactionId { get; init; }

    /// <summary>Reference assigned by the payment provider / gateway.</summary>
    public string? ProviderReference { get; init; }

    /// <summary>Reference from the settlement or payout report.</summary>
    public string? SettlementReference { get; init; }

    /// <summary>Customer-facing or order-level reference.</summary>
    public string? CustomerReference { get; init; }

    /// <summary>Gross transaction amount.</summary>
    public required decimal Amount { get; init; }

    /// <summary>ISO 4217 currency code.</summary>
    public required string CurrencyCode { get; init; }

    /// <summary>Fee charged by the provider (if known).</summary>
    public decimal? Fee { get; init; }

    /// <summary>Net amount after fees (if known).</summary>
    public decimal? NetAmount { get; init; }

    /// <summary>Normalised transaction status.</summary>
    public required NormalisedStatus Status { get; init; }

    /// <summary>Date and time the transaction was initiated or processed.</summary>
    public required DateTimeOffset TransactionDate { get; init; }

    /// <summary>Date the funds were (or are expected to be) settled.</summary>
    public DateOnly? SettlementDate { get; init; }

    /// <summary>Which system this record came from.</summary>
    public required RecordSourceType Source { get; init; }

    /// <summary>Provider name (e.g. "Stripe", "Adyen", "Internal").</summary>
    public required string SourceProvider { get; init; }

    /// <summary>Arbitrary key-value metadata carried through from the source.</summary>
    public Dictionary<string, string> Metadata { get; init; } = new();

    public override string ToString() =>
        $"[{Source}] {TransactionId} | {Amount:F2} {CurrencyCode} | {Status} | {SourceProvider}";
}
