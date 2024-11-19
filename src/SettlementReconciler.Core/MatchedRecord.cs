namespace SettlementReconciler.Core;

/// <summary>
/// A successfully matched set of records from different sources.
/// </summary>
public sealed class MatchedRecord
{
    /// <summary>The internal (merchant-side) record.</summary>
    public required ReconciliationRecord InternalRecord { get; init; }

    /// <summary>The gateway record (present in three-way reconciliation).</summary>
    public ReconciliationRecord? GatewayRecord { get; init; }

    /// <summary>The settlement / payout record.</summary>
    public required ReconciliationRecord SettlementRecord { get; init; }

    /// <summary>How the match was determined.</summary>
    public required MatchType MatchType { get; init; }

    /// <summary>
    /// Confidence score between 0.0 and 1.0.
    /// Exact ID matches are 1.0; fuzzy matches will be lower.
    /// </summary>
    public required double Confidence { get; init; }

    public override string ToString() =>
        $"{InternalRecord.TransactionId} <-> {SettlementRecord.TransactionId} [{MatchType}, {Confidence:P0}]";
}
