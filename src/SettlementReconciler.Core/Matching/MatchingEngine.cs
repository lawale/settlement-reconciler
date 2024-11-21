using System.Diagnostics;
using SettlementReconciler.Core.Configuration;

namespace SettlementReconciler.Core.Matching;

/// <summary>
/// Orchestrates the reconciliation process by running matching strategies in priority order,
/// classifying discrepancies, and assembling the final <see cref="ReconciliationResult"/>.
/// Supports both two-way (internal vs settlement) and three-way (internal vs gateway vs settlement)
/// reconciliation modes.
/// </summary>
public sealed class MatchingEngine
{
    private readonly IReadOnlyList<IMatchingStrategy> _strategies;
    private readonly ReconcilerOptions _options;
    private readonly DiscrepancyClassifier _classifier;

    /// <summary>
    /// Creates a new <see cref="MatchingEngine"/>.
    /// </summary>
    /// <param name="strategies">The matching strategies to apply, in any order (they are sorted by priority internally).</param>
    /// <param name="options">Reconciler configuration options.</param>
    /// <param name="severityRules">Severity mapping for discrepancies. Uses defaults when null.</param>
    public MatchingEngine(
        IEnumerable<IMatchingStrategy> strategies,
        ReconcilerOptions? options = null,
        SeverityRuleSet? severityRules = null)
    {
        ArgumentNullException.ThrowIfNull(strategies);

        _options = options ?? new ReconcilerOptions();
        _strategies = strategies.OrderBy(s => s.Priority).ToList();
        _classifier = new DiscrepancyClassifier(severityRules, _options);
    }

    /// <summary>
    /// Runs the full reconciliation pipeline on the supplied input.
    /// </summary>
    /// <param name="input">The records and metadata for this reconciliation run.</param>
    /// <returns>A complete <see cref="ReconciliationResult"/> with matches, discrepancies, and metrics.</returns>
    public ReconciliationResult Reconcile(ReconciliationInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var stopwatch = Stopwatch.StartNew();
        var reconciledAt = DateTimeOffset.UtcNow;

        var isThreeWay = input.Mode == ReconciliationMode.ThreeWay;

        // Phase 1: Match internal records against settlement records
        var (settlementMatches, unmatchedInternalAfterSettlement, unmatchedSettlement) =
            MatchRecordSets(input.InternalRecords, input.SettlementRecords);

        // Phase 2: If three-way, match internal records against gateway records
        var gatewayMatches = new Dictionary<ReconciliationRecord, MatchAttemptResult>();
        var unmatchedGateway = new List<ReconciliationRecord>();

        if (isThreeWay && input.GatewayRecords is not null)
        {
            var (gwMatches, _, unmatchedGw) =
                MatchRecordSets(input.InternalRecords, input.GatewayRecords);
            gatewayMatches = gwMatches;
            unmatchedGateway = unmatchedGw;
        }

        // Phase 3: Build matched records, classify discrepancies
        var fullyReconciled = new List<MatchedRecord>();
        var reconciledWithVariance = new List<MatchedRecord>();
        var allDiscrepancies = new List<Discrepancy>();
        var unmatchedInternalRecords = new List<UnmatchedRecord>();

        var matchTypeCounts = new Dictionary<MatchType, int>
        {
            [MatchType.ExactId] = 0,
            [MatchType.Composite] = 0,
            [MatchType.Fuzzy] = 0,
            [MatchType.Manual] = 0
        };

        foreach (var internalRecord in input.InternalRecords)
        {
            if (!settlementMatches.TryGetValue(internalRecord, out var settlementResult))
            {
                // No settlement match found
                unmatchedInternalRecords.Add(new UnmatchedRecord
                {
                    Record = internalRecord,
                    Source = RecordSourceType.Internal,
                    Reason = "No matching settlement record found across all strategies"
                });
                continue;
            }

            var settlementRecord = settlementResult.MatchedRecord!;

            // Look up gateway match (may be null)
            ReconciliationRecord? gatewayRecord = null;
            MatchType matchType = settlementResult.MatchType;
            double confidence = settlementResult.Confidence;

            if (isThreeWay && gatewayMatches.TryGetValue(internalRecord, out var gwResult) && gwResult.Matched)
            {
                gatewayRecord = gwResult.MatchedRecord;
                // Use the lower confidence between gateway and settlement matches
                if (gwResult.Confidence < confidence)
                {
                    confidence = gwResult.Confidence;
                }
                // Use the less precise match type
                if (gwResult.MatchType > matchType)
                {
                    matchType = gwResult.MatchType;
                }
            }

            matchTypeCounts[matchType]++;

            // Classify discrepancies for the matched pair/triple
            var discrepancies = _classifier.Classify(internalRecord, settlementRecord, gatewayRecord);

            var matchedRecord = new MatchedRecord
            {
                InternalRecord = internalRecord,
                GatewayRecord = gatewayRecord,
                SettlementRecord = settlementRecord,
                MatchType = matchType,
                Confidence = confidence
            };

            if (discrepancies.Count == 0)
            {
                fullyReconciled.Add(matchedRecord);
            }
            else
            {
                reconciledWithVariance.Add(matchedRecord);
                allDiscrepancies.AddRange(discrepancies);
            }
        }

        // Phase 4: Build unmatched record lists
        var unmatchedSettlementRecords = unmatchedSettlement
            .Select(r => new UnmatchedRecord
            {
                Record = r,
                Source = RecordSourceType.Settlement,
                Reason = "No matching internal record found across all strategies"
            })
            .ToList();

        var unmatchedGatewayRecords = unmatchedGateway
            .Select(r => new UnmatchedRecord
            {
                Record = r,
                Source = RecordSourceType.Gateway,
                Reason = "No matching internal record found across all strategies"
            })
            .ToList();

        // Phase 5: Compute metrics
        int totalMatched = fullyReconciled.Count + reconciledWithVariance.Count;
        int totalInternalRecords = input.InternalRecords.Count;

        double matchRate = totalInternalRecords > 0
            ? (double)totalMatched / totalInternalRecords
            : 0.0;

        double exactMatchRate = totalMatched > 0
            ? (double)matchTypeCounts[MatchType.ExactId] / totalMatched
            : 0.0;

        double compositeMatchRate = totalMatched > 0
            ? (double)matchTypeCounts[MatchType.Composite] / totalMatched
            : 0.0;

        double fuzzyMatchRate = totalMatched > 0
            ? (double)matchTypeCounts[MatchType.Fuzzy] / totalMatched
            : 0.0;

        int criticalCount = allDiscrepancies.Count(d => d.Severity == DiscrepancySeverity.Critical);

        decimal totalAmountVariance = allDiscrepancies
            .Where(d => d.AmountDifference.HasValue)
            .Sum(d => Math.Abs(d.AmountDifference!.Value));

        decimal totalUnreconciledAmount =
            unmatchedInternalRecords.Sum(u => Math.Abs(u.Record.Amount)) +
            unmatchedSettlementRecords.Sum(u => Math.Abs(u.Record.Amount));

        stopwatch.Stop();

        return new ReconciliationResult
        {
            Period = input.Period,
            Provider = input.Provider,
            ReconciledAt = reconciledAt,
            Duration = stopwatch.Elapsed,
            TotalInternalRecords = totalInternalRecords,
            TotalGatewayRecords = input.GatewayRecords?.Count ?? 0,
            TotalSettlementRecords = input.SettlementRecords.Count,
            FullyReconciled = fullyReconciled,
            ReconciledWithVariance = reconciledWithVariance,
            Discrepancies = allDiscrepancies,
            UnmatchedInternal = unmatchedInternalRecords,
            UnmatchedSettlement = unmatchedSettlementRecords,
            UnmatchedGateway = unmatchedGatewayRecords,
            Metrics = new ReconciliationMetrics
            {
                MatchRate = matchRate,
                ExactMatchRate = exactMatchRate,
                CompositeMatchRate = compositeMatchRate,
                FuzzyMatchRate = fuzzyMatchRate,
                DiscrepancyCount = allDiscrepancies.Count,
                CriticalDiscrepancyCount = criticalCount,
                TotalAmountVariance = totalAmountVariance,
                TotalUnreconciledAmount = totalUnreconciledAmount
            }
        };
    }

    /// <summary>
    /// Runs all strategies against two record sets, tracking which candidates have been claimed.
    /// Returns a map of source records to their match results, plus the unmatched records from both sides.
    /// </summary>
    private (
        Dictionary<ReconciliationRecord, MatchAttemptResult> Matches,
        List<ReconciliationRecord> UnmatchedSources,
        List<ReconciliationRecord> UnmatchedCandidates
    ) MatchRecordSets(
        IReadOnlyList<ReconciliationRecord> sourceRecords,
        IReadOnlyList<ReconciliationRecord> candidateRecords)
    {
        var matches = new Dictionary<ReconciliationRecord, MatchAttemptResult>();
        var claimedCandidates = new HashSet<ReconciliationRecord>(ReferenceEqualityComparer.Instance);

        foreach (var source in sourceRecords)
        {
            var availableCandidates = candidateRecords
                .Where(c => !claimedCandidates.Contains(c))
                .ToList();

            if (availableCandidates.Count == 0)
                break;

            var result = TryMatchWithStrategies(source, availableCandidates);
            if (result.Matched && result.MatchedRecord is not null)
            {
                matches[source] = result;
                claimedCandidates.Add(result.MatchedRecord);
            }
        }

        var unmatchedSources = sourceRecords
            .Where(s => !matches.ContainsKey(s))
            .ToList();

        var unmatchedCandidates = candidateRecords
            .Where(c => !claimedCandidates.Contains(c))
            .ToList();

        return (matches, unmatchedSources, unmatchedCandidates);
    }

    /// <summary>
    /// Runs each strategy in priority order against the available candidates,
    /// returning the first successful match or a no-match result.
    /// </summary>
    private MatchAttemptResult TryMatchWithStrategies(
        ReconciliationRecord record,
        IReadOnlyList<ReconciliationRecord> candidates)
    {
        foreach (var strategy in _strategies)
        {
            var result = strategy.TryMatch(record, candidates);
            if (result.Matched)
                return result;
        }

        // No strategy found a match
        return MatchAttemptResult.NoMatch(_strategies.Count > 0
            ? _strategies[^1].Priority switch
            {
                0 => MatchType.ExactId,
                10 => MatchType.Composite,
                20 => MatchType.Fuzzy,
                _ => MatchType.Fuzzy
            }
            : MatchType.ExactId);
    }
}
