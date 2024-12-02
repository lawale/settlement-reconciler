using SettlementReconciler.Core;

namespace SettlementReconciler.Reporting;

/// <summary>
/// A detailed report focused on discrepancies found during reconciliation,
/// including severity breakdowns and suggested actions.
/// </summary>
public sealed class DiscrepancyReport
{
    /// <summary>The date range that was reconciled.</summary>
    public required DateRange Period { get; init; }

    /// <summary>The payment provider being reconciled.</summary>
    public required string Provider { get; init; }

    /// <summary>When this report was generated.</summary>
    public required DateTimeOffset GeneratedAt { get; init; }

    /// <summary>Total number of discrepancies in the reconciliation result.</summary>
    public required int TotalDiscrepancies { get; init; }

    /// <summary>Number of critical-severity discrepancies.</summary>
    public required int CriticalCount { get; init; }

    /// <summary>Number of high-severity discrepancies.</summary>
    public required int HighCount { get; init; }

    /// <summary>Number of medium-severity discrepancies.</summary>
    public required int MediumCount { get; init; }

    /// <summary>Number of low-severity discrepancies.</summary>
    public required int LowCount { get; init; }

    /// <summary>All discrepancies from the reconciliation result.</summary>
    public required List<Discrepancy> Discrepancies { get; init; }

    /// <summary>Count of discrepancies grouped by type.</summary>
    public required Dictionary<DiscrepancyType, int> BreakdownByType { get; init; }

    /// <summary>Count of discrepancies grouped by severity.</summary>
    public required Dictionary<DiscrepancySeverity, int> BreakdownBySeverity { get; init; }

    /// <summary>Recommended follow-up actions based on discrepancy patterns.</summary>
    public required List<SuggestedAction> SuggestedActions { get; init; }
}
