namespace SettlementReconciler.Core;

/// <summary>
/// Represents a single reconciliation discrepancy found between records from different sources.
/// </summary>
public sealed class Discrepancy
{
    /// <summary>The category of discrepancy.</summary>
    public required DiscrepancyType Type { get; init; }

    /// <summary>How severe the discrepancy is.</summary>
    public required DiscrepancySeverity Severity { get; init; }

    /// <summary>The internal record involved (always present).</summary>
    public required ReconciliationRecord InternalRecord { get; init; }

    /// <summary>The gateway record involved (present in three-way reconciliation).</summary>
    public ReconciliationRecord? GatewayRecord { get; init; }

    /// <summary>The settlement record involved (may be null for missing-in-settlement discrepancies).</summary>
    public ReconciliationRecord? SettlementRecord { get; init; }

    /// <summary>Human-readable description of the discrepancy.</summary>
    public required string Description { get; init; }

    /// <summary>Monetary difference when the discrepancy involves amounts.</summary>
    public decimal? AmountDifference { get; init; }

    /// <summary>What was expected (for display/audit purposes).</summary>
    public string? ExpectedValue { get; init; }

    /// <summary>What was actually found (for display/audit purposes).</summary>
    public string? ActualValue { get; init; }

    // --- Resolution tracking ---

    /// <summary>How the discrepancy was resolved (null if still open).</summary>
    public DiscrepancyResolution? Resolution { get; set; }

    /// <summary>Who resolved the discrepancy.</summary>
    public string? ResolvedBy { get; set; }

    /// <summary>When the discrepancy was resolved.</summary>
    public DateTimeOffset? ResolvedAt { get; set; }

    public bool IsResolved => Resolution.HasValue;

    public override string ToString() =>
        $"[{Severity}] {Type}: {Description}";
}
