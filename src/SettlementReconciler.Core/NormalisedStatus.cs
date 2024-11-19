namespace SettlementReconciler.Core;

/// <summary>
/// Canonical transaction status values that provider-specific statuses are mapped into.
/// </summary>
public enum NormalisedStatus
{
    Pending,
    Authorized,
    Captured,
    Settled,
    Failed,
    Reversed,
    Refunded,
    Disputed,
    Abandoned,
    Unknown
}
