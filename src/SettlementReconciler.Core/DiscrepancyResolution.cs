namespace SettlementReconciler.Core;

/// <summary>
/// Tracks how a discrepancy was resolved.
/// </summary>
public enum DiscrepancyResolution
{
    /// <summary>The discrepancy has been investigated and root-caused.</summary>
    Investigated,

    /// <summary>A corrective action (e.g. adjustment, re-settlement) was applied.</summary>
    Corrected,

    /// <summary>The discrepancy was reviewed and accepted as-is (e.g. within tolerance).</summary>
    Accepted,

    /// <summary>The discrepancy was escalated to a higher authority or external party.</summary>
    Escalated
}
