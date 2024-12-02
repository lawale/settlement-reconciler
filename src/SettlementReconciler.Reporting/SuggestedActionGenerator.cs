using SettlementReconciler.Core;

namespace SettlementReconciler.Reporting;

/// <summary>
/// Generates suggested follow-up actions based on discrepancy patterns found
/// during reconciliation.
/// </summary>
public static class SuggestedActionGenerator
{
    /// <summary>
    /// Analyses the reconciliation result and produces a prioritised list of suggested actions.
    /// </summary>
    public static List<SuggestedAction> Generate(ReconciliationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var actions = new List<SuggestedAction>();

        // 1. Critical discrepancies -> Urgent priority
        var criticalDiscrepancies = result.Discrepancies
            .Where(d => d.Severity == DiscrepancySeverity.Critical)
            .ToList();

        if (criticalDiscrepancies.Count > 0)
        {
            actions.Add(new SuggestedAction
            {
                Priority = ActionPriority.Urgent,
                Description = $"Investigate {criticalDiscrepancies.Count} critical discrepancies immediately — potential revenue impact",
                AffectedRecords = criticalDiscrepancies.Select(d => d.InternalRecord).ToList()
            });
        }

        // 2. Unmatched internal records (money we think we collected but no settlement proof)
        if (result.UnmatchedInternal.Count > 0)
        {
            var totalAmount = result.UnmatchedInternal.Sum(u => u.Record.Amount);
            actions.Add(new SuggestedAction
            {
                Priority = ActionPriority.High,
                Description = $"Investigate {result.UnmatchedInternal.Count} internal records ({totalAmount:F2}) missing from settlement",
                AffectedRecords = result.UnmatchedInternal.Select(u => u.Record).ToList()
            });
        }

        // 3. Unmatched settlement records (orphan transactions)
        if (result.UnmatchedSettlement.Count > 0)
        {
            var totalAmount = result.UnmatchedSettlement.Sum(u => u.Record.Amount);
            actions.Add(new SuggestedAction
            {
                Priority = ActionPriority.High,
                Description = $"Investigate {result.UnmatchedSettlement.Count} orphan settlement records ({totalAmount:F2}) — not found in internal system",
                AffectedRecords = result.UnmatchedSettlement.Select(u => u.Record).ToList()
            });
        }

        // 4. Amount mismatches -> Medium priority
        var amountMismatches = result.Discrepancies
            .Where(d => d.Type == DiscrepancyType.AmountMismatch)
            .ToList();

        if (amountMismatches.Count > 0)
        {
            var totalVariance = amountMismatches
                .Where(d => d.AmountDifference.HasValue)
                .Sum(d => Math.Abs(d.AmountDifference!.Value));

            actions.Add(new SuggestedAction
            {
                Priority = ActionPriority.Medium,
                Description = $"Review {amountMismatches.Count} amount mismatches with total variance of {totalVariance:F2}",
                AffectedRecords = amountMismatches.Select(d => d.InternalRecord).ToList()
            });
        }

        // 5. Status mismatches -> Medium priority
        var statusMismatches = result.Discrepancies
            .Where(d => d.Type is DiscrepancyType.InternalSuccessSettlementFailed
                or DiscrepancyType.InternalFailedSettlementSuccess
                or DiscrepancyType.GatewaySettlementStatusMismatch)
            .ToList();

        if (statusMismatches.Count > 0)
        {
            actions.Add(new SuggestedAction
            {
                Priority = ActionPriority.Medium,
                Description = $"Review {statusMismatches.Count} status mismatches between sources",
                AffectedRecords = statusMismatches.Select(d => d.InternalRecord).ToList()
            });
        }

        // 6. Fee mismatches -> Low priority
        var feeMismatches = result.Discrepancies
            .Where(d => d.Type == DiscrepancyType.FeeMismatch)
            .ToList();

        if (feeMismatches.Count > 0)
        {
            actions.Add(new SuggestedAction
            {
                Priority = ActionPriority.Low,
                Description = $"Review {feeMismatches.Count} fee discrepancies with provider",
                AffectedRecords = feeMismatches.Select(d => d.InternalRecord).ToList()
            });
        }

        return actions;
    }
}
