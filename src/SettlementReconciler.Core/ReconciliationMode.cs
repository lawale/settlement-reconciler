namespace SettlementReconciler.Core;

/// <summary>
/// Controls how many data sources participate in the reconciliation.
/// </summary>
public enum ReconciliationMode
{
    /// <summary>Internal records are compared against settlement records only.</summary>
    TwoWay,

    /// <summary>Internal, gateway, and settlement records are all cross-referenced.</summary>
    ThreeWay
}
