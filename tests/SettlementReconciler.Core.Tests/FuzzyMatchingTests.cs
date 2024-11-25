using SettlementReconciler.Core;
using SettlementReconciler.Core.Matching;

namespace SettlementReconciler.Core.Tests;

public sealed class FuzzyMatchingTests
{
    // Default threshold is 0.80
    private readonly FuzzyMatchingStrategy _strategy = new(
        threshold: 0.80,
        dateTolerance: TimeSpan.FromHours(48));

    [Fact]
    public void High_similarity_scores_above_threshold_returns_match()
    {
        // Arrange — exact amount, same date, same customer ref, same status, same fee
        // Expected: Amount (1.0 * 0.35) + Date (1.0 * 0.25) + CustomerRef (1.0 * 0.20) + Status (1.0 * 0.10) + Fee (1.0 * 0.10) = 1.0
        var date = new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

        var record = BuildRecord("INT-100", amount: 1500.00m, date: date,
            customerReference: "ORD-555", status: NormalisedStatus.Settled, fee: 45.00m,
            source: RecordSourceType.Internal);

        var candidates = new List<ReconciliationRecord>
        {
            BuildRecord("SETTLE-200", amount: 1500.00m, date: date,
                customerReference: "ORD-555", status: NormalisedStatus.Settled, fee: 45.00m,
                source: RecordSourceType.Settlement),
        };

        // Act
        var result = _strategy.TryMatch(record, candidates);

        // Assert
        result.Matched.Should().BeTrue();
        result.Confidence.Should().BeGreaterThanOrEqualTo(0.80);
        result.MatchType.Should().Be(MatchType.Fuzzy);
    }

    [Fact]
    public void Low_similarity_scores_below_threshold_returns_no_match()
    {
        // Arrange — different amount, different date (outside tolerance), different customer ref,
        // different status, different fee
        // Expected: all scores are 0.0 => total = 0.0
        var date = new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);
        var farDate = date.AddDays(5); // Well outside 48h tolerance

        var record = BuildRecord("INT-100", amount: 1500.00m, currency: "NGN", date: date,
            customerReference: "ORD-555", status: NormalisedStatus.Settled, fee: 45.00m,
            source: RecordSourceType.Internal);

        var candidates = new List<ReconciliationRecord>
        {
            BuildRecord("SETTLE-200", amount: 9999.00m, currency: "USD", date: farDate,
                customerReference: "ORD-999", status: NormalisedStatus.Failed, fee: 200.00m,
                source: RecordSourceType.Settlement),
        };

        // Act
        var result = _strategy.TryMatch(record, candidates);

        // Assert
        result.Matched.Should().BeFalse();
        result.Confidence.Should().BeLessThan(0.80);
    }

    [Fact]
    public void Amount_weight_dominates_scoring()
    {
        // Arrange — use a low threshold so both candidates can match (we're testing relative scoring)
        var lowThresholdStrategy = new FuzzyMatchingStrategy(threshold: 0.50, dateTolerance: TimeSpan.FromHours(48));

        var date = new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

        // Record with matching amount/currency/date but mismatched customer ref and status
        var record = BuildRecord("INT-100", amount: 1500.00m, currency: "NGN", date: date,
            customerReference: "ORD-AAA", status: NormalisedStatus.Settled, fee: null,
            source: RecordSourceType.Internal);

        // Candidate with same amount/currency/date but different customer ref and status
        var candidateMatching = BuildRecord("SETTLE-200", amount: 1500.00m, currency: "NGN", date: date,
            customerReference: "ORD-BBB", status: NormalisedStatus.Captured, fee: null,
            source: RecordSourceType.Settlement);

        // Candidate with different amount (and same everything else)
        var candidateWrongAmount = BuildRecord("SETTLE-300", amount: 999.00m, currency: "NGN", date: date,
            customerReference: "ORD-AAA", status: NormalisedStatus.Settled, fee: null,
            source: RecordSourceType.Settlement);

        // Act — test with the matching-amount candidate (score ≈ 0.70)
        var resultWithAmountMatch = lowThresholdStrategy.TryMatch(record, new List<ReconciliationRecord> { candidateMatching });

        // Act — test with the wrong-amount candidate (score ≈ 0.60)
        var resultWithWrongAmount = lowThresholdStrategy.TryMatch(record, new List<ReconciliationRecord> { candidateWrongAmount });

        // Assert — matching amount produces higher confidence even though other fields differ
        resultWithAmountMatch.Confidence.Should().BeGreaterThan(resultWithWrongAmount.Confidence);
    }

    [Fact]
    public void Amount_within_variance_gets_partial_credit()
    {
        // Arrange — amount differs by 0.50 (within default 1.00 absolute variance)
        // This should give partial credit (0.5) for amount weight
        var date = new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

        var record = BuildRecord("INT-100", amount: 1500.00m, date: date,
            customerReference: "ORD-555", status: NormalisedStatus.Settled, fee: 45.00m,
            source: RecordSourceType.Internal);

        var candidates = new List<ReconciliationRecord>
        {
            BuildRecord("SETTLE-200", amount: 1500.50m, date: date,
                customerReference: "ORD-555", status: NormalisedStatus.Settled, fee: 45.00m,
                source: RecordSourceType.Settlement),
        };

        // Act
        var result = _strategy.TryMatch(record, candidates);

        // Assert — should still match since amount is within tolerance and all else matches
        result.Matched.Should().BeTrue();
        // But confidence should be less than 1.0 because amount got partial credit (0.5)
        result.Confidence.Should().BeLessThan(1.0);
        result.Confidence.Should().BeGreaterThanOrEqualTo(0.80);
    }

    [Fact]
    public void Compatible_statuses_get_partial_credit()
    {
        // Arrange — Captured and Settled are compatible statuses
        var date = new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

        var record = BuildRecord("INT-100", amount: 1500.00m, date: date,
            status: NormalisedStatus.Captured, source: RecordSourceType.Internal);

        var candidates = new List<ReconciliationRecord>
        {
            BuildRecord("SETTLE-200", amount: 1500.00m, date: date,
                status: NormalisedStatus.Settled, source: RecordSourceType.Settlement),
        };

        // Act
        var result = _strategy.TryMatch(record, candidates);

        // Assert
        result.Matched.Should().BeTrue();
        result.Confidence.Should().BeGreaterThanOrEqualTo(0.80);
    }

    [Fact]
    public void Date_within_double_tolerance_gets_partial_credit()
    {
        // Arrange — date difference is 60 hours: outside 48h but inside 96h (double tolerance)
        var date = new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);
        var farDate = date.AddHours(60);

        var record = BuildRecord("INT-100", amount: 1500.00m, date: date,
            customerReference: "ORD-555", status: NormalisedStatus.Settled, fee: 45.00m,
            source: RecordSourceType.Internal);

        var candidates = new List<ReconciliationRecord>
        {
            BuildRecord("SETTLE-200", amount: 1500.00m, date: farDate,
                customerReference: "ORD-555", status: NormalisedStatus.Settled, fee: 45.00m,
                source: RecordSourceType.Settlement),
        };

        // Act
        var result = _strategy.TryMatch(record, candidates);

        // Assert — date gets partial credit (0.5) instead of full (1.0)
        result.Matched.Should().BeTrue();
        result.Confidence.Should().BeLessThan(1.0);
    }

    [Fact]
    public void Custom_threshold_is_respected()
    {
        // Arrange — use a very high threshold
        var strictStrategy = new FuzzyMatchingStrategy(threshold: 0.99);
        var date = new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

        var record = BuildRecord("INT-100", amount: 1500.00m, date: date,
            customerReference: "ORD-555", status: NormalisedStatus.Captured,
            source: RecordSourceType.Internal);

        var candidates = new List<ReconciliationRecord>
        {
            BuildRecord("SETTLE-200", amount: 1500.00m, date: date,
                customerReference: "ORD-555", status: NormalisedStatus.Settled,
                source: RecordSourceType.Settlement),
        };

        // Act
        var result = strictStrategy.TryMatch(record, candidates);

        // Assert — status mismatch (even compatible) drops below 0.99 threshold
        result.Matched.Should().BeFalse();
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
            TransactionDate = date ?? new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero),
            CustomerReference = customerReference,
            Fee = fee,
            Source = source,
            SourceProvider = source == RecordSourceType.Internal ? "Internal" : "TestProvider"
        };
    }
}
