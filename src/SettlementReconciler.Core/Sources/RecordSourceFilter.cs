namespace SettlementReconciler.Core.Sources;

/// <summary>
/// Optional filter criteria that a <see cref="IRecordSource"/> implementation can use
/// to restrict the records it returns.
/// </summary>
public sealed class RecordSourceFilter
{
    /// <summary>Only include records for this provider (e.g. "Stripe").</summary>
    public string? Provider { get; init; }

    /// <summary>Only include records whose normalised status is in this list.</summary>
    public List<NormalisedStatus>? Statuses { get; init; }

    /// <summary>Minimum gross amount (inclusive).</summary>
    public decimal? MinAmount { get; init; }

    /// <summary>Maximum gross amount (inclusive).</summary>
    public decimal? MaxAmount { get; init; }

    /// <summary>
    /// Returns true if a record passes all non-null filter criteria.
    /// </summary>
    public bool Matches(ReconciliationRecord record)
    {
        if (Provider is not null &&
            !string.Equals(record.SourceProvider, Provider, StringComparison.OrdinalIgnoreCase))
            return false;

        if (Statuses is not null && !Statuses.Contains(record.Status))
            return false;

        if (MinAmount.HasValue && record.Amount < MinAmount.Value)
            return false;

        if (MaxAmount.HasValue && record.Amount > MaxAmount.Value)
            return false;

        return true;
    }
}
