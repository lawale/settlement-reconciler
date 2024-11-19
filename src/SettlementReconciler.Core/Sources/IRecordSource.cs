namespace SettlementReconciler.Core.Sources;

/// <summary>
/// Abstraction for loading reconciliation records from a data source
/// (e.g. database, CSV file, API).
/// </summary>
public interface IRecordSource
{
    /// <summary>
    /// Loads all reconciliation records that fall within the given date range.
    /// </summary>
    /// <param name="dateRange">The inclusive date range to query.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>An immutable list of normalised records.</returns>
    Task<IReadOnlyList<ReconciliationRecord>> LoadAsync(
        DateRange dateRange,
        CancellationToken ct = default);
}
