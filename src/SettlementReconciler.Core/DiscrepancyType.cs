namespace SettlementReconciler.Core;

/// <summary>
/// All known categories of reconciliation discrepancy.
/// </summary>
public enum DiscrepancyType
{
    /// <summary>The gross amount differs between matched records.</summary>
    AmountMismatch,

    /// <summary>Currency codes differ between matched records.</summary>
    CurrencyMismatch,

    /// <summary>The fee or net amount differs between matched records.</summary>
    FeeMismatch,

    /// <summary>Internal shows success but the settlement report shows a failure.</summary>
    InternalSuccessSettlementFailed,

    /// <summary>Internal shows failure but the settlement report shows a success.</summary>
    InternalFailedSettlementSuccess,

    /// <summary>Gateway and settlement statuses disagree.</summary>
    GatewaySettlementStatusMismatch,

    /// <summary>Transaction exists internally and/or at the gateway but is absent from the settlement report.</summary>
    MissingInSettlement,

    /// <summary>Transaction appears in the settlement report but not in the internal system.</summary>
    MissingInInternal,

    /// <summary>Transaction appears in the settlement report but not at the gateway.</summary>
    MissingInGateway,

    /// <summary>Settlement date differs beyond the configured tolerance.</summary>
    SettlementDateMismatch,

    /// <summary>Settlement occurred but later than the expected window.</summary>
    LateSettlement,

    /// <summary>The same transaction appears more than once in the settlement report.</summary>
    DuplicateInSettlement,

    /// <summary>The same transaction appears more than once in the internal system.</summary>
    DuplicateInInternal,

    /// <summary>A reversal appeared without a corresponding original transaction.</summary>
    UnexpectedReversal,

    /// <summary>A reversal was expected (e.g. refund issued) but none appeared in the settlement.</summary>
    MissingReversal
}
