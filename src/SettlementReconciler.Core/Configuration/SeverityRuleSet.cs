namespace SettlementReconciler.Core.Configuration;

/// <summary>
/// Maps each <see cref="DiscrepancyType"/> to a <see cref="DiscrepancySeverity"/>.
/// Inherits from <see cref="Dictionary{TKey,TValue}"/> so callers can override
/// individual rules or iterate over the full set.
/// </summary>
public sealed class SeverityRuleSet : Dictionary<DiscrepancyType, DiscrepancySeverity>
{
    /// <summary>
    /// A sensible set of default severity assignments.
    /// </summary>
    public static SeverityRuleSet Default => new()
    {
        // Amount / currency issues
        [DiscrepancyType.AmountMismatch] = DiscrepancySeverity.High,
        [DiscrepancyType.CurrencyMismatch] = DiscrepancySeverity.Critical,
        [DiscrepancyType.FeeMismatch] = DiscrepancySeverity.Medium,

        // Status contradictions
        [DiscrepancyType.InternalSuccessSettlementFailed] = DiscrepancySeverity.Critical,
        [DiscrepancyType.InternalFailedSettlementSuccess] = DiscrepancySeverity.Critical,
        [DiscrepancyType.GatewaySettlementStatusMismatch] = DiscrepancySeverity.High,

        // Missing records
        [DiscrepancyType.MissingInSettlement] = DiscrepancySeverity.High,
        [DiscrepancyType.MissingInInternal] = DiscrepancySeverity.Critical,
        [DiscrepancyType.MissingInGateway] = DiscrepancySeverity.Medium,

        // Settlement timing
        [DiscrepancyType.SettlementDateMismatch] = DiscrepancySeverity.Low,
        [DiscrepancyType.LateSettlement] = DiscrepancySeverity.Medium,

        // Duplicates
        [DiscrepancyType.DuplicateInSettlement] = DiscrepancySeverity.High,
        [DiscrepancyType.DuplicateInInternal] = DiscrepancySeverity.High,

        // Reversals
        [DiscrepancyType.UnexpectedReversal] = DiscrepancySeverity.Critical,
        [DiscrepancyType.MissingReversal] = DiscrepancySeverity.High
    };
}
