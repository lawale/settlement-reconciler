using SettlementReconciler.Core.Matching;

namespace SettlementReconciler.Core;

/// <summary>
/// Orchestrates the full reconciliation pipeline by wrapping the <see cref="MatchingEngine"/>
/// and providing convenient entry points for running reconciliation from pre-loaded records.
/// </summary>
public sealed class ReconciliationRunner
{
    private readonly MatchingEngine _engine;

    /// <summary>
    /// Creates a new <see cref="ReconciliationRunner"/>.
    /// </summary>
    /// <param name="engine">A <see cref="MatchingEngine"/> instance already configured with strategies and options.</param>
    public ReconciliationRunner(MatchingEngine engine)
    {
        ArgumentNullException.ThrowIfNull(engine);
        _engine = engine;
    }

    /// <summary>
    /// Runs reconciliation by constructing a <see cref="ReconciliationInput"/> from the supplied parameters
    /// and delegating to the matching engine.
    /// </summary>
    /// <param name="internalRecords">Records from the internal (merchant) system.</param>
    /// <param name="settlementRecords">Records from the settlement / payout report.</param>
    /// <param name="period">The date range being reconciled.</param>
    /// <param name="provider">The payment provider name (e.g. "Stripe", "Adyen").</param>
    /// <param name="gatewayRecords">Optional gateway records for three-way reconciliation.</param>
    /// <returns>A complete <see cref="ReconciliationResult"/> with matches, discrepancies, and metrics.</returns>
    public ReconciliationResult Reconcile(
        IReadOnlyList<ReconciliationRecord> internalRecords,
        IReadOnlyList<ReconciliationRecord> settlementRecords,
        DateRange period,
        string provider,
        IReadOnlyList<ReconciliationRecord>? gatewayRecords = null)
    {
        var input = new ReconciliationInput
        {
            InternalRecords = internalRecords,
            SettlementRecords = settlementRecords,
            GatewayRecords = gatewayRecords,
            Period = period,
            Provider = provider
        };

        return _engine.Reconcile(input);
    }

    /// <summary>
    /// Runs reconciliation by delegating directly to the matching engine with the supplied input.
    /// </summary>
    /// <param name="input">The records and metadata for this reconciliation run.</param>
    /// <returns>A complete <see cref="ReconciliationResult"/> with matches, discrepancies, and metrics.</returns>
    public ReconciliationResult Reconcile(ReconciliationInput input) => _engine.Reconcile(input);
}
