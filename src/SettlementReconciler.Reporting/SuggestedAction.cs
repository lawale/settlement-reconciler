using SettlementReconciler.Core;

namespace SettlementReconciler.Reporting;

/// <summary>
/// A recommended follow-up action generated from reconciliation discrepancy patterns.
/// </summary>
public sealed class SuggestedAction
{
    /// <summary>How urgently this action should be addressed.</summary>
    public required ActionPriority Priority { get; init; }

    /// <summary>Human-readable description of the action to take.</summary>
    public required string Description { get; init; }

    /// <summary>The records affected by this action.</summary>
    public required List<ReconciliationRecord> AffectedRecords { get; init; }
}
