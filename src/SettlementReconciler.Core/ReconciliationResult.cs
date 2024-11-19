namespace SettlementReconciler.Core;

/// <summary>
/// The complete output of a reconciliation run, containing matched records, discrepancies,
/// unmatched records, and summary metrics.
/// </summary>
public sealed class ReconciliationResult
{
    /// <summary>The date range that was reconciled.</summary>
    public required DateRange Period { get; init; }

    /// <summary>The payment provider being reconciled.</summary>
    public required string Provider { get; init; }

    /// <summary>When the reconciliation was performed.</summary>
    public required DateTimeOffset ReconciledAt { get; init; }

    /// <summary>How long the reconciliation took.</summary>
    public required TimeSpan Duration { get; init; }

    // --- Record counts ---

    /// <summary>Total number of internal records in the input.</summary>
    public required int TotalInternalRecords { get; init; }

    /// <summary>Total number of gateway records in the input (0 for two-way reconciliation).</summary>
    public required int TotalGatewayRecords { get; init; }

    /// <summary>Total number of settlement records in the input.</summary>
    public required int TotalSettlementRecords { get; init; }

    // --- Matched ---

    /// <summary>Records that matched across all sources with no discrepancies.</summary>
    public required List<MatchedRecord> FullyReconciled { get; init; }

    /// <summary>Records that matched but have one or more non-critical variances.</summary>
    public required List<MatchedRecord> ReconciledWithVariance { get; init; }

    // --- Discrepancies ---

    /// <summary>All discrepancies found during reconciliation.</summary>
    public required List<Discrepancy> Discrepancies { get; init; }

    // --- Unmatched ---

    /// <summary>Internal records with no match in the settlement file.</summary>
    public required List<UnmatchedRecord> UnmatchedInternal { get; init; }

    /// <summary>Settlement records with no match in the internal system.</summary>
    public required List<UnmatchedRecord> UnmatchedSettlement { get; init; }

    /// <summary>Gateway records with no match (three-way reconciliation only).</summary>
    public required List<UnmatchedRecord> UnmatchedGateway { get; init; }

    // --- Metrics ---

    /// <summary>Aggregate statistics for the run.</summary>
    public required ReconciliationMetrics Metrics { get; init; }

    public override string ToString() =>
        $"Reconciliation for {Provider} ({Period}) | " +
        $"Matched={FullyReconciled.Count + ReconciledWithVariance.Count} | " +
        $"Discrepancies={Discrepancies.Count} | " +
        $"Unmatched={UnmatchedInternal.Count + UnmatchedSettlement.Count + UnmatchedGateway.Count}";
}
