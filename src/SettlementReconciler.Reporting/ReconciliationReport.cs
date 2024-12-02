using SettlementReconciler.Core;

namespace SettlementReconciler.Reporting;

/// <summary>
/// A summary report for a reconciliation run, including financial totals,
/// match breakdown, health indicator, and suggested follow-up actions.
/// </summary>
public sealed class ReconciliationReport
{
    /// <summary>The date range that was reconciled.</summary>
    public required DateRange Period { get; init; }

    /// <summary>The payment provider being reconciled.</summary>
    public required string Provider { get; init; }

    /// <summary>Overall health assessment of the reconciliation.</summary>
    public required ReconciliationHealth Health { get; init; }

    // --- Financial summary ---

    /// <summary>Sum of amounts from internal records.</summary>
    public required decimal TotalInternalAmount { get; init; }

    /// <summary>Sum of amounts from settlement records.</summary>
    public required decimal TotalSettlementAmount { get; init; }

    /// <summary>Difference between internal and settlement totals.</summary>
    public required decimal Variance { get; init; }

    /// <summary>Total fees charged across all settlement records.</summary>
    public required decimal TotalFees { get; init; }

    // --- Match breakdown ---

    /// <summary>Total number of records across all sources.</summary>
    public required int TotalRecords { get; init; }

    /// <summary>Number of records that were successfully matched.</summary>
    public required int MatchedRecords { get; init; }

    /// <summary>Number of matched records that have discrepancies.</summary>
    public required int DiscrepancyRecords { get; init; }

    /// <summary>Number of records that could not be matched.</summary>
    public required int UnmatchedRecords { get; init; }

    // --- Discrepancy breakdown ---

    /// <summary>Count of discrepancies grouped by type.</summary>
    public required Dictionary<DiscrepancyType, int> DiscrepanciesByType { get; init; }

    // --- Suggested actions ---

    /// <summary>Recommended follow-up actions based on discrepancy patterns.</summary>
    public required List<SuggestedAction> Actions { get; init; }
}
