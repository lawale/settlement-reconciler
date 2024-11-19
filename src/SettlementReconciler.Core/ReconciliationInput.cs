namespace SettlementReconciler.Core;

/// <summary>
/// Encapsulates all the data needed to run a single reconciliation pass.
/// </summary>
public sealed class ReconciliationInput
{
    /// <summary>Records from the internal (merchant) system.</summary>
    public required IReadOnlyList<ReconciliationRecord> InternalRecords { get; init; }

    /// <summary>
    /// Records from the payment gateway. Null for two-way reconciliation.
    /// </summary>
    public IReadOnlyList<ReconciliationRecord>? GatewayRecords { get; init; }

    /// <summary>Records from the settlement / payout report.</summary>
    public required IReadOnlyList<ReconciliationRecord> SettlementRecords { get; init; }

    /// <summary>The date range being reconciled.</summary>
    public required DateRange Period { get; init; }

    /// <summary>The payment provider name (e.g. "Stripe", "Adyen").</summary>
    public required string Provider { get; init; }

    /// <summary>
    /// Inferred reconciliation mode based on whether gateway records are supplied.
    /// </summary>
    public ReconciliationMode Mode =>
        GatewayRecords is not null ? ReconciliationMode.ThreeWay : ReconciliationMode.TwoWay;
}
