namespace SettlementReconciler.Core;

/// <summary>
/// Describes how two records were matched during reconciliation.
/// </summary>
public enum MatchType
{
    /// <summary>Matched on a single shared identifier (e.g. transaction ID).</summary>
    ExactId,

    /// <summary>Matched on a composite key (e.g. amount + date + reference).</summary>
    Composite,

    /// <summary>Matched using fuzzy/probabilistic logic (e.g. Levenshtein on references).</summary>
    Fuzzy,

    /// <summary>Matched manually by an operator.</summary>
    Manual
}
