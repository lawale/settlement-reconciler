namespace SettlementReconciler.Core.Matching;

/// <summary>
/// A pluggable strategy for attempting to match a single record against a set of candidates.
/// Strategies are executed in <see cref="Priority"/> order (lower values run first).
/// </summary>
public interface IMatchingStrategy
{
    /// <summary>
    /// Execution priority. Lower values are tried first.
    /// Recommended: ExactId = 0, Composite = 10, Fuzzy = 20.
    /// </summary>
    int Priority { get; }

    /// <summary>
    /// Attempts to find a match for <paramref name="record"/> within <paramref name="candidates"/>.
    /// </summary>
    /// <param name="record">The record to match.</param>
    /// <param name="candidates">The pool of candidate records to search.</param>
    /// <returns>A result indicating whether a match was found and with what confidence.</returns>
    MatchAttemptResult TryMatch(
        ReconciliationRecord record,
        IReadOnlyList<ReconciliationRecord> candidates);
}
