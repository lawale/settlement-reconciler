namespace SettlementReconciler.Core;

/// <summary>
/// Aggregate statistics produced by a reconciliation run.
/// </summary>
public sealed class ReconciliationMetrics
{
    /// <summary>Overall match rate (0.0 - 1.0) across all strategies.</summary>
    public required double MatchRate { get; init; }

    /// <summary>Proportion of matches that were exact ID matches.</summary>
    public required double ExactMatchRate { get; init; }

    /// <summary>Proportion of matches that used composite keys.</summary>
    public required double CompositeMatchRate { get; init; }

    /// <summary>Proportion of matches that used fuzzy logic.</summary>
    public required double FuzzyMatchRate { get; init; }

    /// <summary>Total number of discrepancies found.</summary>
    public required int DiscrepancyCount { get; init; }

    /// <summary>Number of discrepancies classified as Critical.</summary>
    public required int CriticalDiscrepancyCount { get; init; }

    /// <summary>Sum of all absolute amount differences across discrepancies.</summary>
    public required decimal TotalAmountVariance { get; init; }

    /// <summary>Total amount of records that could not be reconciled.</summary>
    public required decimal TotalUnreconciledAmount { get; init; }

    public override string ToString() =>
        $"MatchRate={MatchRate:P1} | Discrepancies={DiscrepancyCount} (Critical={CriticalDiscrepancyCount}) | Variance={TotalAmountVariance:F2}";
}
