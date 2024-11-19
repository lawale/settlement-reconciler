namespace SettlementReconciler.Core;

/// <summary>
/// Identifies the origin system of a reconciliation record.
/// </summary>
public enum RecordSourceType
{
    /// <summary>The merchant's own payment system.</summary>
    Internal,

    /// <summary>The payment gateway / processor (e.g. Stripe, Adyen).</summary>
    Gateway,

    /// <summary>The settlement / payout report from the acquirer or gateway.</summary>
    Settlement
}
