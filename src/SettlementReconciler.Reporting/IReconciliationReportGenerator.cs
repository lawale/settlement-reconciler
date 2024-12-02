using SettlementReconciler.Core;

namespace SettlementReconciler.Reporting;

/// <summary>
/// Generates reconciliation reports in various formats from a <see cref="ReconciliationResult"/>.
/// </summary>
public interface IReconciliationReportGenerator
{
    /// <summary>
    /// Generates a summary report with financial totals, match breakdown, and health indicator.
    /// </summary>
    ReconciliationReport GenerateSummary(ReconciliationResult result);

    /// <summary>
    /// Generates a detailed discrepancy report with severity breakdowns and suggested actions.
    /// </summary>
    DiscrepancyReport GenerateDiscrepancyReport(ReconciliationResult result);

    /// <summary>
    /// Exports the reconciliation result as a CSV stream.
    /// The caller is responsible for disposing the returned stream.
    /// </summary>
    Stream ExportToCsv(ReconciliationResult result);
}
