namespace SettlementReconciler.Core.Matching;

/// <summary>
/// The outcome of a single match attempt by an <see cref="IMatchingStrategy"/>.
/// </summary>
public sealed class MatchAttemptResult
{
    /// <summary>Whether a match was found.</summary>
    public required bool Matched { get; init; }

    /// <summary>The candidate record that matched (null when <see cref="Matched"/> is false).</summary>
    public ReconciliationRecord? MatchedRecord { get; init; }

    /// <summary>The type of matching logic that produced this result.</summary>
    public required MatchType MatchType { get; init; }

    /// <summary>
    /// Confidence score between 0.0 and 1.0.
    /// Only meaningful when <see cref="Matched"/> is true.
    /// </summary>
    public required double Confidence { get; init; }

    /// <summary>
    /// Factory for a failed match attempt.
    /// </summary>
    public static MatchAttemptResult NoMatch(MatchType strategy) => new()
    {
        Matched = false,
        MatchedRecord = null,
        MatchType = strategy,
        Confidence = 0.0
    };

    /// <summary>
    /// Factory for a successful match attempt.
    /// </summary>
    public static MatchAttemptResult Success(
        ReconciliationRecord matched,
        MatchType matchType,
        double confidence) => new()
    {
        Matched = true,
        MatchedRecord = matched,
        MatchType = matchType,
        Confidence = confidence
    };

    public override string ToString() =>
        Matched
            ? $"Matched ({MatchType}, {Confidence:P0}): {MatchedRecord?.TransactionId}"
            : $"No match ({MatchType})";
}
