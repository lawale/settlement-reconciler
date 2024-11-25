using SettlementReconciler.Core;
using SettlementReconciler.Core.Configuration;
using SettlementReconciler.Core.Matching;

namespace SettlementReconciler.Core.Tests;

public sealed class MatchingEngineTests
{
    private static readonly DateTimeOffset BaseDate = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateRange Period = new(BaseDate.AddDays(-1), BaseDate.AddDays(1));

    /// <summary>
    /// Creates a standard matching engine with all three strategies enabled.
    /// </summary>
    private static MatchingEngine CreateEngine(ReconcilerOptions? options = null)
    {
        var strategies = new IMatchingStrategy[]
        {
            new ExactIdMatchingStrategy(),
            new CompositeKeyMatchingStrategy(),
            new FuzzyMatchingStrategy(),
        };

        return new MatchingEngine(strategies, options);
    }

    [Fact]
    public void Two_way_reconciliation_with_perfect_matches()
    {
        // Arrange — 3 internal records with exact TransactionId matches in settlement
        var internalRecords = new List<ReconciliationRecord>
        {
            BuildRecord("TXN-001", amount: 100.00m, source: RecordSourceType.Internal),
            BuildRecord("TXN-002", amount: 250.00m, source: RecordSourceType.Internal),
            BuildRecord("TXN-003", amount: 75.50m, source: RecordSourceType.Internal),
        };

        var settlementRecords = new List<ReconciliationRecord>
        {
            BuildRecord("TXN-001", amount: 100.00m, source: RecordSourceType.Settlement),
            BuildRecord("TXN-002", amount: 250.00m, source: RecordSourceType.Settlement),
            BuildRecord("TXN-003", amount: 75.50m, source: RecordSourceType.Settlement),
        };

        var input = new ReconciliationInput
        {
            InternalRecords = internalRecords,
            SettlementRecords = settlementRecords,
            Period = Period,
            Provider = "TestProvider"
        };

        var engine = CreateEngine();

        // Act
        var result = engine.Reconcile(input);

        // Assert
        result.FullyReconciled.Should().HaveCount(3);
        result.ReconciledWithVariance.Should().BeEmpty();
        result.Discrepancies.Should().BeEmpty();
        result.UnmatchedInternal.Should().BeEmpty();
        result.UnmatchedSettlement.Should().BeEmpty();
        result.Metrics.MatchRate.Should().Be(1.0);
    }

    [Fact]
    public void Two_way_with_one_unmatched_per_side()
    {
        // Arrange — 3 internal, 3 settlement, but each side has one unique record
        var internalRecords = new List<ReconciliationRecord>
        {
            BuildRecord("TXN-001", amount: 100.00m, source: RecordSourceType.Internal),
            BuildRecord("TXN-002", amount: 250.00m, source: RecordSourceType.Internal),
            BuildRecord("TXN-ONLY-INT", amount: 500.00m, source: RecordSourceType.Internal),
        };

        var settlementRecords = new List<ReconciliationRecord>
        {
            BuildRecord("TXN-001", amount: 100.00m, source: RecordSourceType.Settlement),
            BuildRecord("TXN-002", amount: 250.00m, source: RecordSourceType.Settlement),
            BuildRecord("TXN-ONLY-SETTLE", amount: 800.00m, source: RecordSourceType.Settlement),
        };

        var input = new ReconciliationInput
        {
            InternalRecords = internalRecords,
            SettlementRecords = settlementRecords,
            Period = Period,
            Provider = "TestProvider"
        };

        var engine = CreateEngine();

        // Act
        var result = engine.Reconcile(input);

        // Assert
        var totalMatched = result.FullyReconciled.Count + result.ReconciledWithVariance.Count;
        totalMatched.Should().Be(2);

        result.UnmatchedInternal.Should().HaveCount(1);
        result.UnmatchedInternal[0].Record.TransactionId.Should().Be("TXN-ONLY-INT");

        result.UnmatchedSettlement.Should().HaveCount(1);
        result.UnmatchedSettlement[0].Record.TransactionId.Should().Be("TXN-ONLY-SETTLE");

        // Match rate should be 2/3 (2 matched out of 3 internal records)
        result.Metrics.MatchRate.Should().BeApproximately(2.0 / 3.0, 0.01);
    }

    [Fact]
    public void Amount_mismatch_generates_discrepancy()
    {
        // Arrange — same ID, different amounts (beyond default 1.00 tolerance)
        var internalRecords = new List<ReconciliationRecord>
        {
            BuildRecord("TXN-001", amount: 500.00m, source: RecordSourceType.Internal),
        };

        var settlementRecords = new List<ReconciliationRecord>
        {
            BuildRecord("TXN-001", amount: 495.00m, source: RecordSourceType.Settlement),
        };

        var input = new ReconciliationInput
        {
            InternalRecords = internalRecords,
            SettlementRecords = settlementRecords,
            Period = Period,
            Provider = "TestProvider"
        };

        var engine = CreateEngine();

        // Act
        var result = engine.Reconcile(input);

        // Assert — records should still match (by exact ID) but produce a discrepancy
        result.FullyReconciled.Should().BeEmpty("there should be a variance");
        result.ReconciledWithVariance.Should().HaveCount(1);
        result.Discrepancies.Should().ContainSingle();
        result.Discrepancies[0].Type.Should().Be(DiscrepancyType.AmountMismatch);
        result.Discrepancies[0].AmountDifference.Should().Be(5.00m);
        result.Discrepancies[0].Severity.Should().Be(DiscrepancySeverity.High);
    }

    [Fact]
    public void Status_mismatch_internal_success_settlement_failed_generates_critical_discrepancy()
    {
        // Arrange — internal shows Captured (success), settlement shows Failed
        var internalRecords = new List<ReconciliationRecord>
        {
            BuildRecord("TXN-001", amount: 300.00m,
                status: NormalisedStatus.Captured, source: RecordSourceType.Internal),
        };

        var settlementRecords = new List<ReconciliationRecord>
        {
            BuildRecord("TXN-001", amount: 300.00m,
                status: NormalisedStatus.Failed, source: RecordSourceType.Settlement),
        };

        var input = new ReconciliationInput
        {
            InternalRecords = internalRecords,
            SettlementRecords = settlementRecords,
            Period = Period,
            Provider = "TestProvider"
        };

        var engine = CreateEngine();

        // Act
        var result = engine.Reconcile(input);

        // Assert
        result.ReconciledWithVariance.Should().HaveCount(1);
        result.Discrepancies.Should().ContainSingle();

        var discrepancy = result.Discrepancies[0];
        discrepancy.Type.Should().Be(DiscrepancyType.InternalSuccessSettlementFailed);
        discrepancy.Severity.Should().Be(DiscrepancySeverity.Critical);
        discrepancy.ExpectedValue.Should().Be(NormalisedStatus.Captured.ToString());
        discrepancy.ActualValue.Should().Be(NormalisedStatus.Failed.ToString());

        result.Metrics.CriticalDiscrepancyCount.Should().Be(1);
    }

    [Fact]
    public void Metrics_calculations_are_correct()
    {
        // Arrange — 5 internal records:
        //   2 perfect exact-ID matches
        //   1 exact-ID match with amount discrepancy
        //   1 unmatched internal
        //   1 unmatched settlement
        var internalRecords = new List<ReconciliationRecord>
        {
            BuildRecord("TXN-001", amount: 100.00m, source: RecordSourceType.Internal),
            BuildRecord("TXN-002", amount: 200.00m, source: RecordSourceType.Internal),
            BuildRecord("TXN-003", amount: 300.00m, source: RecordSourceType.Internal),
            BuildRecord("TXN-ORPHAN-INT", amount: 400.00m, source: RecordSourceType.Internal),
        };

        var settlementRecords = new List<ReconciliationRecord>
        {
            BuildRecord("TXN-001", amount: 100.00m, source: RecordSourceType.Settlement),
            BuildRecord("TXN-002", amount: 200.00m, source: RecordSourceType.Settlement),
            BuildRecord("TXN-003", amount: 290.00m, source: RecordSourceType.Settlement), // amount mismatch
            BuildRecord("TXN-ORPHAN-SETTLE", amount: 600.00m, source: RecordSourceType.Settlement),
        };

        var input = new ReconciliationInput
        {
            InternalRecords = internalRecords,
            SettlementRecords = settlementRecords,
            Period = Period,
            Provider = "TestProvider"
        };

        var engine = CreateEngine();

        // Act
        var result = engine.Reconcile(input);

        // Assert — metrics
        var metrics = result.Metrics;

        // 3 matched out of 4 internal records
        metrics.MatchRate.Should().BeApproximately(3.0 / 4.0, 0.01);

        // All 3 matches should be ExactId
        metrics.ExactMatchRate.Should().BeApproximately(1.0, 0.01);
        metrics.CompositeMatchRate.Should().Be(0.0);
        metrics.FuzzyMatchRate.Should().Be(0.0);

        // 1 amount discrepancy
        metrics.DiscrepancyCount.Should().Be(1);
        metrics.CriticalDiscrepancyCount.Should().Be(0);

        // Amount variance: |300 - 290| = 10
        metrics.TotalAmountVariance.Should().Be(10.00m);

        // Unreconciled amount: |400| (unmatched internal) + |600| (unmatched settlement)
        metrics.TotalUnreconciledAmount.Should().Be(1000.00m);

        // Verify record counts
        result.TotalInternalRecords.Should().Be(4);
        result.TotalSettlementRecords.Should().Be(4);
        result.TotalGatewayRecords.Should().Be(0);
    }

    [Fact]
    public void Multiple_discrepancy_types_are_all_captured()
    {
        // Arrange — match with both amount mismatch AND status mismatch
        var internalRecords = new List<ReconciliationRecord>
        {
            BuildRecord("TXN-001", amount: 500.00m,
                status: NormalisedStatus.Captured, source: RecordSourceType.Internal),
        };

        var settlementRecords = new List<ReconciliationRecord>
        {
            BuildRecord("TXN-001", amount: 490.00m,
                status: NormalisedStatus.Failed, source: RecordSourceType.Settlement),
        };

        var input = new ReconciliationInput
        {
            InternalRecords = internalRecords,
            SettlementRecords = settlementRecords,
            Period = Period,
            Provider = "TestProvider"
        };

        var engine = CreateEngine();

        // Act
        var result = engine.Reconcile(input);

        // Assert
        result.ReconciledWithVariance.Should().HaveCount(1);
        result.Discrepancies.Should().HaveCountGreaterThanOrEqualTo(2);

        var discrepancyTypes = result.Discrepancies.Select(d => d.Type).ToHashSet();
        discrepancyTypes.Should().Contain(DiscrepancyType.AmountMismatch);
        discrepancyTypes.Should().Contain(DiscrepancyType.InternalSuccessSettlementFailed);
    }

    [Fact]
    public void Engine_uses_strategies_in_priority_order()
    {
        // Arrange — record can be matched by composite key, but exact ID should win
        // because ExactIdMatchingStrategy has priority 0 vs CompositeKey at 10
        var internalRecords = new List<ReconciliationRecord>
        {
            BuildRecord("TXN-001", amount: 100.00m, source: RecordSourceType.Internal),
        };

        var settlementRecords = new List<ReconciliationRecord>
        {
            BuildRecord("TXN-001", amount: 100.00m, source: RecordSourceType.Settlement),
        };

        var input = new ReconciliationInput
        {
            InternalRecords = internalRecords,
            SettlementRecords = settlementRecords,
            Period = Period,
            Provider = "TestProvider"
        };

        var engine = CreateEngine();

        // Act
        var result = engine.Reconcile(input);

        // Assert — should use ExactId, not Composite or Fuzzy
        result.FullyReconciled.Should().HaveCount(1);
        result.FullyReconciled[0].MatchType.Should().Be(MatchType.ExactId);
        result.FullyReconciled[0].Confidence.Should().Be(1.0);
    }

    [Fact]
    public void Reconciliation_mode_is_two_way_when_no_gateway_records()
    {
        // Arrange
        var input = new ReconciliationInput
        {
            InternalRecords = new List<ReconciliationRecord>
            {
                BuildRecord("TXN-001", amount: 100.00m, source: RecordSourceType.Internal),
            },
            SettlementRecords = new List<ReconciliationRecord>
            {
                BuildRecord("TXN-001", amount: 100.00m, source: RecordSourceType.Settlement),
            },
            Period = Period,
            Provider = "TestProvider"
        };

        // Assert
        input.Mode.Should().Be(ReconciliationMode.TwoWay);

        var engine = CreateEngine();
        var result = engine.Reconcile(input);

        result.UnmatchedGateway.Should().BeEmpty();
        result.TotalGatewayRecords.Should().Be(0);
    }

    [Fact]
    public void Empty_input_produces_empty_result_with_zero_metrics()
    {
        // Arrange
        var input = new ReconciliationInput
        {
            InternalRecords = new List<ReconciliationRecord>(),
            SettlementRecords = new List<ReconciliationRecord>(),
            Period = Period,
            Provider = "TestProvider"
        };

        var engine = CreateEngine();

        // Act
        var result = engine.Reconcile(input);

        // Assert
        result.FullyReconciled.Should().BeEmpty();
        result.ReconciledWithVariance.Should().BeEmpty();
        result.Discrepancies.Should().BeEmpty();
        result.UnmatchedInternal.Should().BeEmpty();
        result.UnmatchedSettlement.Should().BeEmpty();
        result.Metrics.MatchRate.Should().Be(0.0);
        result.Metrics.DiscrepancyCount.Should().Be(0);
        result.Metrics.TotalAmountVariance.Should().Be(0m);
        result.Metrics.TotalUnreconciledAmount.Should().Be(0m);
    }

    // --- Helpers ---

    private static ReconciliationRecord BuildRecord(
        string transactionId,
        decimal amount = 100.00m,
        string currency = "NGN",
        DateTimeOffset? date = null,
        NormalisedStatus status = NormalisedStatus.Settled,
        string? customerReference = null,
        decimal? fee = null,
        RecordSourceType source = RecordSourceType.Internal)
    {
        return new ReconciliationRecord
        {
            TransactionId = transactionId,
            Amount = amount,
            CurrencyCode = currency,
            Status = status,
            TransactionDate = date ?? BaseDate,
            CustomerReference = customerReference,
            Fee = fee,
            Source = source,
            SourceProvider = source == RecordSourceType.Internal ? "Internal" : "TestProvider"
        };
    }
}
