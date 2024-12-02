namespace SettlementReconciler.Reporting;

/// <summary>
/// Indicates the overall health of a reconciliation run.
/// </summary>
public enum ReconciliationHealth
{
    /// <summary>All records matched with no discrepancies.</summary>
    Healthy,

    /// <summary>Some discrepancies or a match rate below threshold.</summary>
    Warning,

    /// <summary>One or more critical discrepancies were found.</summary>
    Critical
}
