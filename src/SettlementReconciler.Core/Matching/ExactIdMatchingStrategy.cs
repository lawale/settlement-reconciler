namespace SettlementReconciler.Core.Matching;

/// <summary>
/// Matches records by exact identifier comparison.
/// Checks TransactionId-to-TransactionId, TransactionId-to-ProviderReference,
/// and ProviderReference-to-SettlementReference. All comparisons are case-insensitive.
/// Priority 0 (highest) — always runs first.
/// </summary>
public sealed class ExactIdMatchingStrategy : IMatchingStrategy
{
    /// <inheritdoc />
    public int Priority => 0;

    /// <inheritdoc />
    public MatchAttemptResult TryMatch(
        ReconciliationRecord record,
        IReadOnlyList<ReconciliationRecord> candidates)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(candidates);

        foreach (var candidate in candidates)
        {
            if (IsExactIdMatch(record, candidate))
            {
                return MatchAttemptResult.Success(candidate, MatchType.ExactId, confidence: 1.0);
            }
        }

        return MatchAttemptResult.NoMatch(MatchType.ExactId);
    }

    private static bool IsExactIdMatch(ReconciliationRecord source, ReconciliationRecord candidate)
    {
        // TransactionId == TransactionId
        if (string.Equals(source.TransactionId, candidate.TransactionId, StringComparison.OrdinalIgnoreCase))
            return true;

        // TransactionId == ProviderReference (either direction)
        if (candidate.ProviderReference is not null &&
            string.Equals(source.TransactionId, candidate.ProviderReference, StringComparison.OrdinalIgnoreCase))
            return true;

        if (source.ProviderReference is not null &&
            string.Equals(source.ProviderReference, candidate.TransactionId, StringComparison.OrdinalIgnoreCase))
            return true;

        // ProviderReference == SettlementReference (either direction)
        if (source.ProviderReference is not null && candidate.SettlementReference is not null &&
            string.Equals(source.ProviderReference, candidate.SettlementReference, StringComparison.OrdinalIgnoreCase))
            return true;

        if (source.SettlementReference is not null && candidate.ProviderReference is not null &&
            string.Equals(source.SettlementReference, candidate.ProviderReference, StringComparison.OrdinalIgnoreCase))
            return true;

        return false;
    }
}
