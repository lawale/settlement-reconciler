namespace SettlementReconciler.Core.Matching;

/// <summary>
/// Matches records using a composite key of Amount + TransactionDate (within tolerance)
/// and optionally CustomerReference. Confidence ranges from 0.85 to 0.95 depending on
/// how many fields participate in the match.
/// Priority 10 — runs after exact ID matching.
/// </summary>
public sealed class CompositeKeyMatchingStrategy : IMatchingStrategy
{
    private readonly TimeSpan _dateTolerance;

    /// <summary>
    /// Creates a new <see cref="CompositeKeyMatchingStrategy"/>.
    /// </summary>
    /// <param name="dateTolerance">
    /// Maximum allowed difference between transaction dates. Defaults to 24 hours.
    /// </param>
    public CompositeKeyMatchingStrategy(TimeSpan? dateTolerance = null)
    {
        _dateTolerance = dateTolerance ?? TimeSpan.FromHours(24);
    }

    /// <inheritdoc />
    public int Priority => 10;

    /// <inheritdoc />
    public MatchAttemptResult TryMatch(
        ReconciliationRecord record,
        IReadOnlyList<ReconciliationRecord> candidates)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(candidates);

        ReconciliationRecord? bestCandidate = null;
        double bestConfidence = 0.0;

        foreach (var candidate in candidates)
        {
            var confidence = ScoreComposite(record, candidate);
            if (confidence > bestConfidence)
            {
                bestConfidence = confidence;
                bestCandidate = candidate;
            }
        }

        if (bestCandidate is not null && bestConfidence >= 0.85)
        {
            return MatchAttemptResult.Success(bestCandidate, MatchType.Composite, bestConfidence);
        }

        return MatchAttemptResult.NoMatch(MatchType.Composite);
    }

    /// <summary>
    /// Scores a candidate against the source record. Returns 0.0 if the mandatory fields
    /// (Amount + TransactionDate within tolerance) do not match, otherwise 0.85 - 0.95.
    /// </summary>
    private double ScoreComposite(ReconciliationRecord source, ReconciliationRecord candidate)
    {
        // Amount must match exactly
        if (source.Amount != candidate.Amount)
            return 0.0;

        // Currency must match
        if (!string.Equals(source.CurrencyCode, candidate.CurrencyCode, StringComparison.OrdinalIgnoreCase))
            return 0.0;

        // TransactionDate must be within tolerance
        var dateDifference = (source.TransactionDate - candidate.TransactionDate).Duration();
        if (dateDifference > _dateTolerance)
            return 0.0;

        // Base confidence for Amount + Date match
        double confidence = 0.85;

        // Boost for matching CustomerReference (+0.05)
        if (source.CustomerReference is not null &&
            candidate.CustomerReference is not null &&
            string.Equals(source.CustomerReference, candidate.CustomerReference, StringComparison.OrdinalIgnoreCase))
        {
            confidence += 0.05;
        }

        // Boost for matching Status (+0.03)
        if (source.Status == candidate.Status)
        {
            confidence += 0.03;
        }

        // Boost for very close date match (within 1 hour) (+0.02)
        if (dateDifference <= TimeSpan.FromHours(1))
        {
            confidence += 0.02;
        }

        // Cap at 0.95 — composite matches never reach 1.0
        return Math.Min(confidence, 0.95);
    }
}
