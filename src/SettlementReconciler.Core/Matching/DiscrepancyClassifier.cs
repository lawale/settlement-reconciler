using SettlementReconciler.Core.Configuration;

namespace SettlementReconciler.Core.Matching;

/// <summary>
/// Compares a matched pair (or triple) of reconciliation records and produces
/// a list of <see cref="Discrepancy"/> objects for every detected variance.
/// </summary>
public sealed class DiscrepancyClassifier
{
    private readonly SeverityRuleSet _severityRules;
    private readonly ReconcilerOptions _options;

    /// <summary>
    /// Creates a new <see cref="DiscrepancyClassifier"/>.
    /// </summary>
    /// <param name="severityRules">Severity mapping for each discrepancy type. Uses defaults when null.</param>
    /// <param name="options">Reconciler options that control variance thresholds. Uses defaults when null.</param>
    public DiscrepancyClassifier(
        SeverityRuleSet? severityRules = null,
        ReconcilerOptions? options = null)
    {
        _severityRules = severityRules ?? SeverityRuleSet.Default;
        _options = options ?? new ReconcilerOptions();
    }

    /// <summary>
    /// Classifies all discrepancies between an internal record and its matched settlement record.
    /// Optionally includes a gateway record for three-way checks.
    /// </summary>
    /// <param name="internalRecord">The internal (merchant-side) record.</param>
    /// <param name="settlementRecord">The matched settlement record.</param>
    /// <param name="gatewayRecord">The matched gateway record (null for two-way reconciliation).</param>
    /// <returns>A list of all discrepancies found. Empty if the records are fully consistent.</returns>
    public List<Discrepancy> Classify(
        ReconciliationRecord internalRecord,
        ReconciliationRecord settlementRecord,
        ReconciliationRecord? gatewayRecord = null)
    {
        ArgumentNullException.ThrowIfNull(internalRecord);
        ArgumentNullException.ThrowIfNull(settlementRecord);

        var discrepancies = new List<Discrepancy>();

        CheckAmountMismatch(internalRecord, settlementRecord, gatewayRecord, discrepancies);
        CheckCurrencyMismatch(internalRecord, settlementRecord, gatewayRecord, discrepancies);
        CheckFeeMismatch(internalRecord, settlementRecord, gatewayRecord, discrepancies);
        CheckStatusMismatches(internalRecord, settlementRecord, gatewayRecord, discrepancies);
        CheckSettlementDateMismatch(internalRecord, settlementRecord, gatewayRecord, discrepancies);

        return discrepancies;
    }

    private void CheckAmountMismatch(
        ReconciliationRecord internal_,
        ReconciliationRecord settlement,
        ReconciliationRecord? gateway,
        List<Discrepancy> discrepancies)
    {
        var diff = Math.Abs(internal_.Amount - settlement.Amount);
        if (diff == 0m)
            return;

        var percentageDiff = internal_.Amount != 0
            ? diff / Math.Abs(internal_.Amount)
            : diff;

        // Only flag as a discrepancy if beyond tolerance
        if (diff <= _options.AmountVarianceAbsolute && percentageDiff <= _options.AmountVariancePercentage)
            return;

        discrepancies.Add(new Discrepancy
        {
            Type = DiscrepancyType.AmountMismatch,
            Severity = GetSeverity(DiscrepancyType.AmountMismatch),
            InternalRecord = internal_,
            SettlementRecord = settlement,
            GatewayRecord = gateway,
            Description = $"Amount mismatch: internal {internal_.Amount:F2} {internal_.CurrencyCode} vs settlement {settlement.Amount:F2} {settlement.CurrencyCode}",
            AmountDifference = internal_.Amount - settlement.Amount,
            ExpectedValue = $"{internal_.Amount:F2} {internal_.CurrencyCode}",
            ActualValue = $"{settlement.Amount:F2} {settlement.CurrencyCode}"
        });
    }

    private void CheckCurrencyMismatch(
        ReconciliationRecord internal_,
        ReconciliationRecord settlement,
        ReconciliationRecord? gateway,
        List<Discrepancy> discrepancies)
    {
        if (string.Equals(internal_.CurrencyCode, settlement.CurrencyCode, StringComparison.OrdinalIgnoreCase))
            return;

        discrepancies.Add(new Discrepancy
        {
            Type = DiscrepancyType.CurrencyMismatch,
            Severity = GetSeverity(DiscrepancyType.CurrencyMismatch),
            InternalRecord = internal_,
            SettlementRecord = settlement,
            GatewayRecord = gateway,
            Description = $"Currency mismatch: internal {internal_.CurrencyCode} vs settlement {settlement.CurrencyCode}",
            ExpectedValue = internal_.CurrencyCode,
            ActualValue = settlement.CurrencyCode
        });
    }

    private void CheckFeeMismatch(
        ReconciliationRecord internal_,
        ReconciliationRecord settlement,
        ReconciliationRecord? gateway,
        List<Discrepancy> discrepancies)
    {
        // Only check fees if both sides report them
        if (internal_.Fee is null || settlement.Fee is null)
            return;

        var feeDiff = Math.Abs(internal_.Fee.Value - settlement.Fee.Value);
        if (feeDiff == 0m)
            return;

        // Allow small fee variances using the same absolute threshold
        if (feeDiff <= _options.AmountVarianceAbsolute)
            return;

        discrepancies.Add(new Discrepancy
        {
            Type = DiscrepancyType.FeeMismatch,
            Severity = GetSeverity(DiscrepancyType.FeeMismatch),
            InternalRecord = internal_,
            SettlementRecord = settlement,
            GatewayRecord = gateway,
            Description = $"Fee mismatch: internal {internal_.Fee.Value:F2} vs settlement {settlement.Fee.Value:F2}",
            AmountDifference = internal_.Fee.Value - settlement.Fee.Value,
            ExpectedValue = $"{internal_.Fee.Value:F2}",
            ActualValue = $"{settlement.Fee.Value:F2}"
        });
    }

    private void CheckStatusMismatches(
        ReconciliationRecord internal_,
        ReconciliationRecord settlement,
        ReconciliationRecord? gateway,
        List<Discrepancy> discrepancies)
    {
        // Internal success, settlement failed
        if (IsSuccessStatus(internal_.Status) && IsFailedStatus(settlement.Status))
        {
            discrepancies.Add(new Discrepancy
            {
                Type = DiscrepancyType.InternalSuccessSettlementFailed,
                Severity = GetSeverity(DiscrepancyType.InternalSuccessSettlementFailed),
                InternalRecord = internal_,
                SettlementRecord = settlement,
                GatewayRecord = gateway,
                Description = $"Internal shows {internal_.Status} but settlement shows {settlement.Status}",
                ExpectedValue = internal_.Status.ToString(),
                ActualValue = settlement.Status.ToString()
            });
        }

        // Internal failed, settlement success
        if (IsFailedStatus(internal_.Status) && IsSuccessStatus(settlement.Status))
        {
            discrepancies.Add(new Discrepancy
            {
                Type = DiscrepancyType.InternalFailedSettlementSuccess,
                Severity = GetSeverity(DiscrepancyType.InternalFailedSettlementSuccess),
                InternalRecord = internal_,
                SettlementRecord = settlement,
                GatewayRecord = gateway,
                Description = $"Internal shows {internal_.Status} but settlement shows {settlement.Status}",
                ExpectedValue = internal_.Status.ToString(),
                ActualValue = settlement.Status.ToString()
            });
        }

        // Gateway vs settlement status mismatch (three-way only)
        if (gateway is not null &&
            gateway.Status != settlement.Status &&
            !AreStatusesEquivalent(gateway.Status, settlement.Status))
        {
            discrepancies.Add(new Discrepancy
            {
                Type = DiscrepancyType.GatewaySettlementStatusMismatch,
                Severity = GetSeverity(DiscrepancyType.GatewaySettlementStatusMismatch),
                InternalRecord = internal_,
                SettlementRecord = settlement,
                GatewayRecord = gateway,
                Description = $"Gateway shows {gateway.Status} but settlement shows {settlement.Status}",
                ExpectedValue = gateway.Status.ToString(),
                ActualValue = settlement.Status.ToString()
            });
        }
    }

    private void CheckSettlementDateMismatch(
        ReconciliationRecord internal_,
        ReconciliationRecord settlement,
        ReconciliationRecord? gateway,
        List<Discrepancy> discrepancies)
    {
        // Only check if both records have settlement dates
        if (internal_.SettlementDate is null || settlement.SettlementDate is null)
            return;

        var daysDifference = Math.Abs(
            internal_.SettlementDate.Value.DayNumber - settlement.SettlementDate.Value.DayNumber);

        if (daysDifference == 0)
            return;

        // Convert date tolerance to days for settlement date comparison
        var toleranceDays = (int)Math.Ceiling(_options.DateTolerance.TotalDays);

        if (daysDifference <= toleranceDays)
            return;

        discrepancies.Add(new Discrepancy
        {
            Type = DiscrepancyType.SettlementDateMismatch,
            Severity = GetSeverity(DiscrepancyType.SettlementDateMismatch),
            InternalRecord = internal_,
            SettlementRecord = settlement,
            GatewayRecord = gateway,
            Description = $"Settlement date mismatch: internal {internal_.SettlementDate.Value} vs settlement {settlement.SettlementDate.Value} ({daysDifference} day(s) difference)",
            ExpectedValue = internal_.SettlementDate.Value.ToString("O"),
            ActualValue = settlement.SettlementDate.Value.ToString("O")
        });
    }

    private DiscrepancySeverity GetSeverity(DiscrepancyType type)
    {
        return _severityRules.TryGetValue(type, out var severity)
            ? severity
            : DiscrepancySeverity.Medium; // Fallback if not configured
    }

    private static bool IsSuccessStatus(NormalisedStatus status) =>
        status is NormalisedStatus.Captured
            or NormalisedStatus.Settled
            or NormalisedStatus.Authorized;

    private static bool IsFailedStatus(NormalisedStatus status) =>
        status is NormalisedStatus.Failed
            or NormalisedStatus.Abandoned;

    /// <summary>
    /// Determines whether two statuses are logically equivalent (e.g. Captured and Settled
    /// both represent successful payment flow and should not be flagged as a status mismatch).
    /// </summary>
    private static bool AreStatusesEquivalent(NormalisedStatus a, NormalisedStatus b)
    {
        if (a == b) return true;

        // Treat Captured and Settled as equivalent in settlement context
        if ((a is NormalisedStatus.Captured && b is NormalisedStatus.Settled) ||
            (a is NormalisedStatus.Settled && b is NormalisedStatus.Captured))
            return true;

        // Treat Refunded and Reversed as equivalent
        if ((a is NormalisedStatus.Refunded && b is NormalisedStatus.Reversed) ||
            (a is NormalisedStatus.Reversed && b is NormalisedStatus.Refunded))
            return true;

        return false;
    }
}
