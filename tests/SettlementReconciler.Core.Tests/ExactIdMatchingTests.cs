using SettlementReconciler.Core;
using SettlementReconciler.Core.Matching;

namespace SettlementReconciler.Core.Tests;

public sealed class ExactIdMatchingTests
{
    private readonly ExactIdMatchingStrategy _strategy = new();

    [Fact]
    public void TransactionId_exact_match_returns_confidence_1_0()
    {
        // Arrange
        var record = BuildRecord("TXN-001", source: RecordSourceType.Internal);
        var candidates = new List<ReconciliationRecord>
        {
            BuildRecord("TXN-002", source: RecordSourceType.Settlement),
            BuildRecord("TXN-001", source: RecordSourceType.Settlement),
        };

        // Act
        var result = _strategy.TryMatch(record, candidates);

        // Assert
        result.Matched.Should().BeTrue();
        result.Confidence.Should().Be(1.0);
        result.MatchType.Should().Be(MatchType.ExactId);
        result.MatchedRecord!.TransactionId.Should().Be("TXN-001");
    }

    [Fact]
    public void TransactionId_to_ProviderReference_cross_match_succeeds()
    {
        // Arrange — internal record has TransactionId that matches a settlement's ProviderReference
        var record = BuildRecord("INT-500", source: RecordSourceType.Internal);
        var candidates = new List<ReconciliationRecord>
        {
            BuildRecord("SETTLE-700", providerReference: "INT-500", source: RecordSourceType.Settlement),
        };

        // Act
        var result = _strategy.TryMatch(record, candidates);

        // Assert
        result.Matched.Should().BeTrue();
        result.Confidence.Should().Be(1.0);
        result.MatchedRecord!.TransactionId.Should().Be("SETTLE-700");
    }

    [Fact]
    public void ProviderReference_to_TransactionId_reverse_cross_match_succeeds()
    {
        // Arrange — internal record's ProviderReference matches a settlement's TransactionId
        var record = BuildRecord("INT-600", providerReference: "GW-REF-100", source: RecordSourceType.Internal);
        var candidates = new List<ReconciliationRecord>
        {
            BuildRecord("GW-REF-100", source: RecordSourceType.Settlement),
        };

        // Act
        var result = _strategy.TryMatch(record, candidates);

        // Assert
        result.Matched.Should().BeTrue();
        result.Confidence.Should().Be(1.0);
    }

    [Fact]
    public void No_match_returns_Matched_false()
    {
        // Arrange
        var record = BuildRecord("TXN-999", source: RecordSourceType.Internal);
        var candidates = new List<ReconciliationRecord>
        {
            BuildRecord("TXN-001", source: RecordSourceType.Settlement),
            BuildRecord("TXN-002", source: RecordSourceType.Settlement),
        };

        // Act
        var result = _strategy.TryMatch(record, candidates);

        // Assert
        result.Matched.Should().BeFalse();
        result.MatchedRecord.Should().BeNull();
        result.MatchType.Should().Be(MatchType.ExactId);
        result.Confidence.Should().Be(0.0);
    }

    [Fact]
    public void Case_insensitive_matching_works()
    {
        // Arrange
        var record = BuildRecord("txn-abc-123", source: RecordSourceType.Internal);
        var candidates = new List<ReconciliationRecord>
        {
            BuildRecord("TXN-ABC-123", source: RecordSourceType.Settlement),
        };

        // Act
        var result = _strategy.TryMatch(record, candidates);

        // Assert
        result.Matched.Should().BeTrue();
        result.Confidence.Should().Be(1.0);
    }

    [Fact]
    public void ProviderReference_to_SettlementReference_cross_match_succeeds()
    {
        // Arrange
        var record = BuildRecord(
            "INT-800",
            providerReference: "GW-800",
            source: RecordSourceType.Internal);

        var candidates = new List<ReconciliationRecord>
        {
            BuildRecord(
                "SETTLE-800",
                settlementReference: "GW-800",
                source: RecordSourceType.Settlement),
        };

        // Act
        var result = _strategy.TryMatch(record, candidates);

        // Assert
        result.Matched.Should().BeTrue();
        result.Confidence.Should().Be(1.0);
    }

    [Fact]
    public void Empty_candidate_list_returns_no_match()
    {
        // Arrange
        var record = BuildRecord("TXN-001", source: RecordSourceType.Internal);
        var candidates = new List<ReconciliationRecord>();

        // Act
        var result = _strategy.TryMatch(record, candidates);

        // Assert
        result.Matched.Should().BeFalse();
    }

    // --- Helpers ---

    private static ReconciliationRecord BuildRecord(
        string transactionId,
        string? providerReference = null,
        string? settlementReference = null,
        RecordSourceType source = RecordSourceType.Internal,
        decimal amount = 100.00m,
        string currency = "NGN")
    {
        return new ReconciliationRecord
        {
            TransactionId = transactionId,
            ProviderReference = providerReference,
            SettlementReference = settlementReference,
            Amount = amount,
            CurrencyCode = currency,
            Status = NormalisedStatus.Settled,
            TransactionDate = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero),
            Source = source,
            SourceProvider = source == RecordSourceType.Internal ? "Internal" : "TestProvider"
        };
    }
}
