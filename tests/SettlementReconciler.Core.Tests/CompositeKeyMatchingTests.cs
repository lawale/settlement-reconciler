using SettlementReconciler.Core;
using SettlementReconciler.Core.Matching;

namespace SettlementReconciler.Core.Tests;

public sealed class CompositeKeyMatchingTests
{
    private readonly CompositeKeyMatchingStrategy _strategy = new(dateTolerance: TimeSpan.FromHours(24));

    [Fact]
    public void Amount_Date_Currency_match_returns_confidence_at_least_0_85()
    {
        // Arrange
        var date = new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

        var record = BuildRecord("INT-100", amount: 500.00m, currency: "NGN", date: date,
            source: RecordSourceType.Internal);

        var candidates = new List<ReconciliationRecord>
        {
            BuildRecord("SETTLE-200", amount: 500.00m, currency: "NGN", date: date,
                source: RecordSourceType.Settlement),
        };

        // Act
        var result = _strategy.TryMatch(record, candidates);

        // Assert
        result.Matched.Should().BeTrue();
        result.Confidence.Should().BeGreaterThanOrEqualTo(0.85);
        result.MatchType.Should().Be(MatchType.Composite);
    }

    [Fact]
    public void Amount_mismatch_returns_no_match()
    {
        // Arrange
        var date = new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

        var record = BuildRecord("INT-100", amount: 500.00m, currency: "NGN", date: date,
            source: RecordSourceType.Internal);

        var candidates = new List<ReconciliationRecord>
        {
            BuildRecord("SETTLE-200", amount: 499.00m, currency: "NGN", date: date,
                source: RecordSourceType.Settlement),
        };

        // Act
        var result = _strategy.TryMatch(record, candidates);

        // Assert
        result.Matched.Should().BeFalse();
    }

    [Fact]
    public void Date_outside_tolerance_returns_no_match()
    {
        // Arrange — dates are 25 hours apart, exceeding the 24-hour tolerance
        var internalDate = new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);
        var settlementDate = internalDate.AddHours(25);

        var record = BuildRecord("INT-100", amount: 500.00m, currency: "NGN", date: internalDate,
            source: RecordSourceType.Internal);

        var candidates = new List<ReconciliationRecord>
        {
            BuildRecord("SETTLE-200", amount: 500.00m, currency: "NGN", date: settlementDate,
                source: RecordSourceType.Settlement),
        };

        // Act
        var result = _strategy.TryMatch(record, candidates);

        // Assert
        result.Matched.Should().BeFalse();
    }

    [Fact]
    public void CustomerReference_match_boosts_confidence()
    {
        // Arrange
        var date = new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

        var record = BuildRecord("INT-100", amount: 500.00m, currency: "NGN", date: date,
            customerReference: "ORD-12345", source: RecordSourceType.Internal);

        var candidates = new List<ReconciliationRecord>
        {
            BuildRecord("SETTLE-200", amount: 500.00m, currency: "NGN", date: date,
                customerReference: "ORD-12345", source: RecordSourceType.Settlement),
        };

        // Act
        var result = _strategy.TryMatch(record, candidates);

        // Assert
        result.Matched.Should().BeTrue();
        result.Confidence.Should().BeGreaterThan(0.85);
    }

    [Fact]
    public void Currency_mismatch_returns_no_match()
    {
        // Arrange
        var date = new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

        var record = BuildRecord("INT-100", amount: 500.00m, currency: "NGN", date: date,
            source: RecordSourceType.Internal);

        var candidates = new List<ReconciliationRecord>
        {
            BuildRecord("SETTLE-200", amount: 500.00m, currency: "USD", date: date,
                source: RecordSourceType.Settlement),
        };

        // Act
        var result = _strategy.TryMatch(record, candidates);

        // Assert
        result.Matched.Should().BeFalse();
    }

    [Fact]
    public void Date_within_tolerance_matches_successfully()
    {
        // Arrange — dates are 12 hours apart, within the 24-hour tolerance
        var internalDate = new DateTimeOffset(2026, 1, 15, 6, 0, 0, TimeSpan.Zero);
        var settlementDate = internalDate.AddHours(12);

        var record = BuildRecord("INT-100", amount: 250.00m, currency: "NGN", date: internalDate,
            source: RecordSourceType.Internal);

        var candidates = new List<ReconciliationRecord>
        {
            BuildRecord("SETTLE-200", amount: 250.00m, currency: "NGN", date: settlementDate,
                source: RecordSourceType.Settlement),
        };

        // Act
        var result = _strategy.TryMatch(record, candidates);

        // Assert
        result.Matched.Should().BeTrue();
        result.Confidence.Should().BeGreaterThanOrEqualTo(0.85);
    }

    [Fact]
    public void Matching_status_boosts_confidence()
    {
        // Arrange
        var date = new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

        var record = BuildRecord("INT-100", amount: 500.00m, currency: "NGN", date: date,
            status: NormalisedStatus.Settled, source: RecordSourceType.Internal);

        var candidates = new List<ReconciliationRecord>
        {
            BuildRecord("SETTLE-200", amount: 500.00m, currency: "NGN", date: date,
                status: NormalisedStatus.Settled, source: RecordSourceType.Settlement),
        };

        // Act
        var result = _strategy.TryMatch(record, candidates);

        // Assert
        result.Matched.Should().BeTrue();
        // Status match adds 0.03, close date adds 0.02 = 0.90
        result.Confidence.Should().BeGreaterThanOrEqualTo(0.90);
    }

    [Fact]
    public void Confidence_is_capped_at_0_95()
    {
        // Arrange — all boosts active: same status (+0.03), close date (+0.02), same customer ref (+0.05)
        var date = new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

        var record = BuildRecord("INT-100", amount: 500.00m, currency: "NGN", date: date,
            status: NormalisedStatus.Settled, customerReference: "CUST-1", source: RecordSourceType.Internal);

        var candidates = new List<ReconciliationRecord>
        {
            BuildRecord("SETTLE-200", amount: 500.00m, currency: "NGN", date: date,
                status: NormalisedStatus.Settled, customerReference: "CUST-1", source: RecordSourceType.Settlement),
        };

        // Act
        var result = _strategy.TryMatch(record, candidates);

        // Assert
        result.Matched.Should().BeTrue();
        result.Confidence.Should().BeLessThanOrEqualTo(0.95);
    }

    // --- Helpers ---

    private static ReconciliationRecord BuildRecord(
        string transactionId,
        decimal amount = 100.00m,
        string currency = "NGN",
        DateTimeOffset? date = null,
        NormalisedStatus status = NormalisedStatus.Settled,
        string? customerReference = null,
        RecordSourceType source = RecordSourceType.Internal)
    {
        return new ReconciliationRecord
        {
            TransactionId = transactionId,
            Amount = amount,
            CurrencyCode = currency,
            Status = status,
            TransactionDate = date ?? new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero),
            CustomerReference = customerReference,
            Source = source,
            SourceProvider = source == RecordSourceType.Internal ? "Internal" : "TestProvider"
        };
    }
}
