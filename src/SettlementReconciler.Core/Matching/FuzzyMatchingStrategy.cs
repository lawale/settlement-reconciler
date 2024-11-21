namespace SettlementReconciler.Core.Matching;

/// <summary>
/// Matches records using weighted scoring across multiple fields.
/// Each field that matches contributes its weight to the total confidence score.
/// The candidate with the highest score above the configured threshold wins.
///
/// Field weights:
///   Amount            0.35
///   TransactionDate   0.25
///   CustomerReference 0.20
///   Status            0.10
///   Fee               0.10
///
/// Priority 20 — runs after exact ID and composite key strategies.
/// </summary>
public sealed class FuzzyMatchingStrategy : IMatchingStrategy
{
    private const double WeightAmount = 0.35;
    private const double WeightDate = 0.25;
    private const double WeightCustomerReference = 0.20;
    private const double WeightStatus = 0.10;
    private const double WeightFee = 0.10;

    private readonly double _threshold;
    private readonly TimeSpan _dateTolerance;
    private readonly decimal _amountVarianceAbsolute;
    private readonly decimal _amountVariancePercentage;

    /// <summary>
    /// Creates a new <see cref="FuzzyMatchingStrategy"/>.
    /// </summary>
    /// <param name="threshold">Minimum confidence score to accept a match. Default 0.80.</param>
    /// <param name="dateTolerance">Maximum date difference for full date-weight credit. Default 48 hours.</param>
    /// <param name="amountVarianceAbsolute">Maximum absolute amount difference for full amount-weight credit. Default 1.00.</param>
    /// <param name="amountVariancePercentage">Maximum proportional amount difference for full amount-weight credit. Default 0.01 (1%).</param>
    public FuzzyMatchingStrategy(
        double threshold = 0.80,
        TimeSpan? dateTolerance = null,
        decimal amountVarianceAbsolute = 1.00m,
        decimal amountVariancePercentage = 0.01m)
    {
        _threshold = threshold;
        _dateTolerance = dateTolerance ?? TimeSpan.FromHours(48);
        _amountVarianceAbsolute = amountVarianceAbsolute;
        _amountVariancePercentage = amountVariancePercentage;
    }

    /// <inheritdoc />
    public int Priority => 20;

    /// <inheritdoc />
    public MatchAttemptResult TryMatch(
        ReconciliationRecord record,
        IReadOnlyList<ReconciliationRecord> candidates)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(candidates);

        ReconciliationRecord? bestCandidate = null;
        double bestScore = 0.0;

        foreach (var candidate in candidates)
        {
            var score = ComputeScore(record, candidate);
            if (score > bestScore)
            {
                bestScore = score;
                bestCandidate = candidate;
            }
        }

        if (bestCandidate is not null && bestScore >= _threshold)
        {
            return MatchAttemptResult.Success(bestCandidate, MatchType.Fuzzy, bestScore);
        }

        return MatchAttemptResult.NoMatch(MatchType.Fuzzy);
    }

    private double ComputeScore(ReconciliationRecord source, ReconciliationRecord candidate)
    {
        double score = 0.0;

        // --- Amount (weight 0.35) ---
        score += ScoreAmount(source, candidate) * WeightAmount;

        // --- TransactionDate (weight 0.25) ---
        score += ScoreDate(source, candidate) * WeightDate;

        // --- CustomerReference (weight 0.20) ---
        score += ScoreCustomerReference(source, candidate) * WeightCustomerReference;

        // --- Status (weight 0.10) ---
        score += ScoreStatus(source, candidate) * WeightStatus;

        // --- Fee (weight 0.10) ---
        score += ScoreFee(source, candidate) * WeightFee;

        return score;
    }

    /// <summary>
    /// Returns 1.0 for exact amount match (same currency), 0.5 for amount within tolerance,
    /// 0.0 otherwise. Currency mismatch always returns 0.0.
    /// </summary>
    private double ScoreAmount(ReconciliationRecord source, ReconciliationRecord candidate)
    {
        if (!string.Equals(source.CurrencyCode, candidate.CurrencyCode, StringComparison.OrdinalIgnoreCase))
            return 0.0;

        if (source.Amount == candidate.Amount)
            return 1.0;

        var absoluteDiff = Math.Abs(source.Amount - candidate.Amount);
        var percentageDiff = source.Amount != 0
            ? absoluteDiff / Math.Abs(source.Amount)
            : absoluteDiff;

        if (absoluteDiff <= _amountVarianceAbsolute || percentageDiff <= _amountVariancePercentage)
            return 0.5;

        return 0.0;
    }

    /// <summary>
    /// Returns 1.0 if dates are within tolerance, with partial credit for dates within 2x tolerance.
    /// </summary>
    private double ScoreDate(ReconciliationRecord source, ReconciliationRecord candidate)
    {
        var difference = (source.TransactionDate - candidate.TransactionDate).Duration();

        if (difference <= _dateTolerance)
            return 1.0;

        // Partial credit for dates within double tolerance
        var doubleTolerance = _dateTolerance + _dateTolerance;
        if (difference <= doubleTolerance)
            return 0.5;

        return 0.0;
    }

    /// <summary>
    /// Returns 1.0 for exact case-insensitive match, 0.0 otherwise.
    /// If both references are null/empty, returns 0.5 (neutral — not penalised, not rewarded).
    /// </summary>
    private static double ScoreCustomerReference(ReconciliationRecord source, ReconciliationRecord candidate)
    {
        var sourceRef = source.CustomerReference;
        var candidateRef = candidate.CustomerReference;

        var sourceEmpty = string.IsNullOrWhiteSpace(sourceRef);
        var candidateEmpty = string.IsNullOrWhiteSpace(candidateRef);

        if (sourceEmpty && candidateEmpty)
            return 0.5;

        if (sourceEmpty || candidateEmpty)
            return 0.0;

        return string.Equals(sourceRef, candidateRef, StringComparison.OrdinalIgnoreCase) ? 1.0 : 0.0;
    }

    /// <summary>
    /// Returns 1.0 for identical status, 0.5 for compatible statuses
    /// (e.g. Captured and Settled are related), 0.0 otherwise.
    /// </summary>
    private static double ScoreStatus(ReconciliationRecord source, ReconciliationRecord candidate)
    {
        if (source.Status == candidate.Status)
            return 1.0;

        // Treat certain status pairs as compatible (partial credit)
        if (AreStatusesCompatible(source.Status, candidate.Status))
            return 0.5;

        return 0.0;
    }

    /// <summary>
    /// Returns 1.0 for exact fee match, 0.5 if both have fees and they are close, 0.0 otherwise.
    /// If neither record has a fee, returns 0.5 (neutral).
    /// </summary>
    private double ScoreFee(ReconciliationRecord source, ReconciliationRecord candidate)
    {
        if (source.Fee is null && candidate.Fee is null)
            return 0.5;

        if (source.Fee is null || candidate.Fee is null)
            return 0.0;

        if (source.Fee.Value == candidate.Fee.Value)
            return 1.0;

        var feeDiff = Math.Abs(source.Fee.Value - candidate.Fee.Value);
        if (feeDiff <= _amountVarianceAbsolute)
            return 0.5;

        return 0.0;
    }

    /// <summary>
    /// Determines whether two normalised statuses are logically compatible
    /// (i.e. represent the same transaction lifecycle, just at different stages).
    /// </summary>
    private static bool AreStatusesCompatible(NormalisedStatus a, NormalisedStatus b)
    {
        // Order the pair so we can check just one direction
        var pair = (Min: (int)a < (int)b ? a : b, Max: (int)a < (int)b ? b : a);

        return pair switch
        {
            (NormalisedStatus.Authorized, NormalisedStatus.Captured) => true,
            (NormalisedStatus.Authorized, NormalisedStatus.Settled) => true,
            (NormalisedStatus.Captured, NormalisedStatus.Settled) => true,
            (NormalisedStatus.Pending, NormalisedStatus.Authorized) => true,
            (NormalisedStatus.Pending, NormalisedStatus.Captured) => true,
            (NormalisedStatus.Refunded, NormalisedStatus.Reversed) => true,
            _ => false
        };
    }
}
