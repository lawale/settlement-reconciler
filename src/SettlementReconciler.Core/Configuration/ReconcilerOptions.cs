namespace SettlementReconciler.Core.Configuration;

/// <summary>
/// Tuning parameters for the reconciliation engine.
/// </summary>
public sealed class ReconcilerOptions
{
    /// <summary>
    /// Minimum confidence score (0.0 - 1.0) required for a fuzzy match to be accepted.
    /// Default: 0.80.
    /// </summary>
    public double FuzzyMatchThreshold { get; set; } = 0.80;

    /// <summary>
    /// Maximum allowed difference between transaction dates for a match to be considered valid.
    /// Default: 24 hours.
    /// </summary>
    public TimeSpan DateTolerance { get; set; } = TimeSpan.FromHours(24);

    /// <summary>
    /// Maximum absolute amount difference (in the transaction currency) that is treated as
    /// an acceptable variance rather than a discrepancy.
    /// Default: 1.00.
    /// </summary>
    public decimal AmountVarianceAbsolute { get; set; } = 1.00m;

    /// <summary>
    /// Maximum proportional amount difference (e.g. 0.01 = 1 %) that is treated as
    /// an acceptable variance rather than a discrepancy.
    /// Default: 0.01 (1 %).
    /// </summary>
    public decimal AmountVariancePercentage { get; set; } = 0.01m;
}
