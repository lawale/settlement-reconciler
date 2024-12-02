using SettlementReconciler.Core;

namespace SettlementReconciler.Reporting;

/// <summary>
/// Default implementation of <see cref="IReconciliationReportGenerator"/> that produces
/// summary reports, discrepancy reports, and CSV exports.
/// </summary>
public sealed class DefaultReportGenerator : IReconciliationReportGenerator
{
    /// <inheritdoc />
    public ReconciliationReport GenerateSummary(ReconciliationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var totalInternalAmount = ComputeSourceTotal(result, r =>
            result.FullyReconciled.Select(m => m.InternalRecord)
            .Concat(result.ReconciledWithVariance.Select(m => m.InternalRecord))
            .Concat(result.UnmatchedInternal.Select(u => u.Record)));

        var totalSettlementAmount = ComputeSourceTotal(result, r =>
            result.FullyReconciled.Select(m => m.SettlementRecord)
            .Concat(result.ReconciledWithVariance.Select(m => m.SettlementRecord))
            .Concat(result.UnmatchedSettlement.Select(u => u.Record)));

        var totalFees = result.FullyReconciled.Select(m => m.SettlementRecord.Fee ?? 0m)
            .Concat(result.ReconciledWithVariance.Select(m => m.SettlementRecord.Fee ?? 0m))
            .Concat(result.UnmatchedSettlement.Select(u => u.Record.Fee ?? 0m))
            .Sum();

        var variance = totalInternalAmount - totalSettlementAmount;

        var discrepanciesByType = result.Discrepancies
            .GroupBy(d => d.Type)
            .ToDictionary(g => g.Key, g => g.Count());

        var actions = SuggestedActionGenerator.Generate(result);

        var health = DetermineHealth(result);

        var matched = result.FullyReconciled.Count + result.ReconciledWithVariance.Count;
        var totalRecords = result.TotalInternalRecords + result.TotalSettlementRecords + result.TotalGatewayRecords;
        var unmatchedCount = result.UnmatchedInternal.Count + result.UnmatchedSettlement.Count + result.UnmatchedGateway.Count;

        return new ReconciliationReport
        {
            Period = result.Period,
            Provider = result.Provider,
            Health = health,
            TotalInternalAmount = totalInternalAmount,
            TotalSettlementAmount = totalSettlementAmount,
            Variance = variance,
            TotalFees = totalFees,
            TotalRecords = totalRecords,
            MatchedRecords = matched,
            DiscrepancyRecords = result.Discrepancies.Count,
            UnmatchedRecords = unmatchedCount,
            DiscrepanciesByType = discrepanciesByType,
            Actions = actions
        };
    }

    /// <inheritdoc />
    public DiscrepancyReport GenerateDiscrepancyReport(ReconciliationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var breakdownByType = result.Discrepancies
            .GroupBy(d => d.Type)
            .ToDictionary(g => g.Key, g => g.Count());

        var breakdownBySeverity = result.Discrepancies
            .GroupBy(d => d.Severity)
            .ToDictionary(g => g.Key, g => g.Count());

        var actions = SuggestedActionGenerator.Generate(result);

        return new DiscrepancyReport
        {
            Period = result.Period,
            Provider = result.Provider,
            GeneratedAt = DateTimeOffset.UtcNow,
            TotalDiscrepancies = result.Discrepancies.Count,
            CriticalCount = breakdownBySeverity.GetValueOrDefault(DiscrepancySeverity.Critical),
            HighCount = breakdownBySeverity.GetValueOrDefault(DiscrepancySeverity.High),
            MediumCount = breakdownBySeverity.GetValueOrDefault(DiscrepancySeverity.Medium),
            LowCount = breakdownBySeverity.GetValueOrDefault(DiscrepancySeverity.Low),
            Discrepancies = result.Discrepancies,
            BreakdownByType = breakdownByType,
            BreakdownBySeverity = breakdownBySeverity,
            SuggestedActions = actions
        };
    }

    /// <inheritdoc />
    public Stream ExportToCsv(ReconciliationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var stream = new MemoryStream();
        using var writer = new StreamWriter(stream, leaveOpen: true);

        // Header
        writer.WriteLine("Type,TransactionId,Source,Amount,Currency,Status,MatchType,Confidence,DiscrepancyType,Severity,Description");

        // Fully reconciled
        foreach (var match in result.FullyReconciled)
        {
            writer.WriteLine($"Matched,{Escape(match.InternalRecord.TransactionId)},Internal,{match.InternalRecord.Amount},{match.InternalRecord.CurrencyCode},{match.InternalRecord.Status},{match.MatchType},{match.Confidence:F2},,,");
        }

        // Reconciled with variance
        foreach (var match in result.ReconciledWithVariance)
        {
            writer.WriteLine($"MatchedWithVariance,{Escape(match.InternalRecord.TransactionId)},Internal,{match.InternalRecord.Amount},{match.InternalRecord.CurrencyCode},{match.InternalRecord.Status},{match.MatchType},{match.Confidence:F2},,,");
        }

        // Discrepancies
        foreach (var disc in result.Discrepancies)
        {
            writer.WriteLine($"Discrepancy,{Escape(disc.InternalRecord.TransactionId)},Internal,{disc.InternalRecord.Amount},{disc.InternalRecord.CurrencyCode},{disc.InternalRecord.Status},,, {disc.Type},{disc.Severity},{Escape(disc.Description)}");
        }

        // Unmatched internal
        foreach (var unmatched in result.UnmatchedInternal)
        {
            writer.WriteLine($"UnmatchedInternal,{Escape(unmatched.Record.TransactionId)},{unmatched.Source},{unmatched.Record.Amount},{unmatched.Record.CurrencyCode},{unmatched.Record.Status},,,,, {Escape(unmatched.Reason)}");
        }

        // Unmatched settlement
        foreach (var unmatched in result.UnmatchedSettlement)
        {
            writer.WriteLine($"UnmatchedSettlement,{Escape(unmatched.Record.TransactionId)},{unmatched.Source},{unmatched.Record.Amount},{unmatched.Record.CurrencyCode},{unmatched.Record.Status},,,,, {Escape(unmatched.Reason)}");
        }

        writer.Flush();
        stream.Position = 0;
        return stream;
    }

    private static decimal ComputeSourceTotal(
        ReconciliationResult result,
        Func<ReconciliationResult, IEnumerable<ReconciliationRecord>> selector)
    {
        return selector(result).Sum(r => r.Amount);
    }

    private static ReconciliationHealth DetermineHealth(ReconciliationResult result)
    {
        if (result.Metrics.CriticalDiscrepancyCount > 0)
            return ReconciliationHealth.Critical;

        if (result.Metrics.MatchRate < 0.95 || result.Discrepancies.Count > 0)
            return ReconciliationHealth.Warning;

        return ReconciliationHealth.Healthy;
    }

    private static string Escape(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}
