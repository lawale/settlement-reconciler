namespace SettlementReconciler.Core;

/// <summary>
/// A record from one source that could not be matched to any record in the other sources.
/// </summary>
public sealed class UnmatchedRecord
{
    /// <summary>The unmatched reconciliation record.</summary>
    public required ReconciliationRecord Record { get; init; }

    /// <summary>Which source the unmatched record came from.</summary>
    public required RecordSourceType Source { get; init; }

    /// <summary>Human-readable explanation of why the record could not be matched.</summary>
    public required string Reason { get; init; }

    public override string ToString() =>
        $"[{Source}] {Record.TransactionId}: {Reason}";
}
