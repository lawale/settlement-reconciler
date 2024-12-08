# SettlementReconciler.NET

Automated three-way reconciliation engine for payment transactions. Matches internal records against gateway and settlement files, classifies discrepancies, and generates actionable reports for operations teams.

Built as a companion to my payment engineering writing at [olawalelawal.dev](https://olawalelawal.dev).

## The Problem

Every fintech that processes payments eventually faces the same crisis: their database says one thing, the gateway says another, and the settlement file from the bank says something else entirely. Manual reconciliation works for the first hundred transactions. By the time you're processing thousands a day across multiple providers, you need an engine.

This library provides the reconciliation engine you'll eventually need -- starting from where most teams end up, not where they start:

- **Three matching strategies** that run in priority order (exact ID, composite key, fuzzy weighted scoring)
- **15 discrepancy types** across 4 severity levels, with sensible default classifications
- **Configurable CSV parsing** for any settlement file format (Paystack, Stripe, or your custom provider)
- **Report generation** with financial summaries, severity breakdowns, and suggested remediation actions

## Packages

| Package | Description |
|---------|-------------|
| `SettlementReconciler` (Core) | Matching engine, discrepancy classification, reconciliation runner |
| `SettlementReconciler.Parsers` | Settlement file parsers (CSV with configurable column mappings) |
| `SettlementReconciler.Reporting` | Summary/discrepancy report generation, CSV export |
| `SettlementReconciler.AspNetCore` | DI extensions and ASP.NET Core health check |

## Quick Start

### Two-Way Reconciliation (Internal vs Settlement)

```csharp
using SettlementReconciler.Core;
using SettlementReconciler.Core.Configuration;
using SettlementReconciler.Core.Matching;
using SettlementReconciler.Parsers;
using SettlementReconciler.Parsers.Csv;

// 1. Define column mapping for your provider (Paystack example)
var mapping = new CsvColumnMapping
{
    TransactionId = "reference",
    Amount = "amount",
    Currency = "currency",
    Status = "status",
    TransactionDate = "paidAt",
    Fee = "fees",
    CustomerReference = "customer_email",
    StatusMappings = new Dictionary<string, NormalisedStatus>
    {
        ["success"] = NormalisedStatus.Settled,
        ["failed"] = NormalisedStatus.Failed,
        ["reversed"] = NormalisedStatus.Reversed,
    },
    DateFormat = "yyyy-MM-dd"
};

// 2. Parse the settlement file
var parser = new CsvSettlementParser(mapping);
var metadata = new SettlementFileMetadata
{
    Provider = "paystack",
    FileType = "settlement",
    ExpectedDate = new DateOnly(2026, 1, 15),
    ExpectedCurrency = "NGN"
};

await using var stream = File.OpenRead("paystack_settlement_20260115.csv");
var parseResult = await parser.ParseAsync(stream, metadata);

// 3. Create the matching engine with all three strategies
var options = new ReconcilerOptions
{
    FuzzyMatchThreshold = 0.80,
    DateTolerance = TimeSpan.FromHours(24),
    AmountVarianceAbsolute = 1.00m,
    AmountVariancePercentage = 0.01m
};

var engine = new MatchingEngine(
    new IMatchingStrategy[]
    {
        new ExactIdMatchingStrategy(),
        new CompositeKeyMatchingStrategy(options.DateTolerance),
        new FuzzyMatchingStrategy(
            threshold: options.FuzzyMatchThreshold,
            dateTolerance: options.DateTolerance,
            amountVarianceAbsolute: options.AmountVarianceAbsolute,
            amountVariancePercentage: options.AmountVariancePercentage)
    },
    options);

// 4. Run reconciliation
var runner = new ReconciliationRunner(engine);

var result = runner.Reconcile(
    internalRecords: yourInternalRecords,
    settlementRecords: parseResult.Records,
    period: new DateRange(
        new DateTimeOffset(2026, 1, 15, 0, 0, 0, TimeSpan.Zero),
        new DateTimeOffset(2026, 1, 16, 0, 0, 0, TimeSpan.Zero)),
    provider: "paystack");

// 5. Check results
Console.WriteLine($"Match rate: {result.Metrics.MatchRate:P1}");
Console.WriteLine($"Fully reconciled: {result.FullyReconciled.Count}");
Console.WriteLine($"With variance: {result.ReconciledWithVariance.Count}");
Console.WriteLine($"Discrepancies: {result.Discrepancies.Count}");
Console.WriteLine($"Critical: {result.Metrics.CriticalDiscrepancyCount}");
```

### ASP.NET Core Integration

```csharp
var builder = WebApplication.CreateBuilder(args);

// Register reconciliation engine with all strategies, report generator, and runner
builder.Services.AddSettlementReconciler(options =>
{
    options.FuzzyMatchThreshold = 0.80;
    options.DateTolerance = TimeSpan.FromHours(24);
    options.AmountVarianceAbsolute = 1.00m;
    options.AmountVariancePercentage = 0.01m;
});

// Add health check
builder.Services.AddHealthChecks()
    .AddCheck<ReconciliationHealthCheck>("reconciliation");

var app = builder.Build();
```

## Matching Strategies

Three matching strategies run in priority order. The engine tries each strategy in sequence and stops at the first successful match:

| Strategy | Priority | Confidence | Use Case |
|----------|----------|------------|----------|
| **Exact ID** | 0 (first) | 1.0 | TransactionId or ProviderReference matches exactly (case-insensitive) |
| **Composite Key** | 10 | 0.85--0.95 | Amount + Date + Currency must match; boosts for CustomerReference, Status, close dates |
| **Fuzzy** | 20 (last) | Configurable (>=0.80) | Weighted scoring across all fields with partial credit |

### Fuzzy Match Weights

| Field | Weight | Scoring |
|-------|--------|---------|
| Amount | 0.35 | 1.0 exact, 0.5 within tolerance, 0.0 otherwise |
| Transaction Date | 0.25 | 1.0 within tolerance, 0.5 within 2x tolerance, 0.0 otherwise |
| Customer Reference | 0.20 | 1.0 exact match, 0.5 both null/empty, 0.0 otherwise |
| Status | 0.10 | 1.0 identical, 0.5 compatible (e.g. Captured/Settled), 0.0 otherwise |
| Fee | 0.10 | 1.0 exact match, 0.5 within tolerance or both null, 0.0 otherwise |

## Discrepancy Classification

15 discrepancy types across 4 severity levels (defaults from `SeverityRuleSet.Default`):

| Severity | Types | Example |
|----------|-------|---------|
| **Critical** | `InternalSuccessSettlementFailed`, `InternalFailedSettlementSuccess`, `MissingInInternal`, `CurrencyMismatch`, `UnexpectedReversal` | Settlement shows success for a transaction your system recorded as failed |
| **High** | `AmountMismatch`, `GatewaySettlementStatusMismatch`, `MissingInSettlement`, `DuplicateInSettlement`, `DuplicateInInternal`, `MissingReversal` | Money at risk situations -- needs immediate investigation |
| **Medium** | `FeeMismatch`, `MissingInGateway`, `LateSettlement` | Needs investigation within SLA |
| **Low** | `SettlementDateMismatch` | Informational -- track for trends |

Severity mappings are fully configurable via `SeverityRuleSet`. Override individual rules or supply your own complete set.

## CSV Parser Configuration

The CSV parser supports configurable column mappings for different payment providers:

### Paystack (amounts in major units)

```csharp
var paystackMapping = new CsvColumnMapping
{
    TransactionId = "reference",
    Amount = "amount",
    Currency = "currency",
    Status = "status",
    TransactionDate = "paidAt",
    Fee = "fees",
    CustomerReference = "customer_email",
    StatusMappings = new Dictionary<string, NormalisedStatus>
    {
        ["success"] = NormalisedStatus.Settled,
        ["failed"] = NormalisedStatus.Failed,
        ["reversed"] = NormalisedStatus.Reversed,
    },
    DateFormat = "yyyy-MM-dd"
};
```

### Stripe (amounts in minor units)

```csharp
var stripeMapping = new CsvColumnMapping
{
    TransactionId = "id",
    Amount = "amount",
    Currency = "currency",
    Status = "status",
    TransactionDate = "created",
    Fee = "fee",
    CustomerReference = "customer",
    AmountInMinorUnits = true,       // 250000 cents -> 2500.00 dollars
    MinorUnitDecimalPlaces = 2,
    StatusMappings = new Dictionary<string, NormalisedStatus>
    {
        ["succeeded"] = NormalisedStatus.Settled,
        ["failed"] = NormalisedStatus.Failed,
        ["refunded"] = NormalisedStatus.Refunded,
    },
    DateFormat = "yyyy-MM-dd'T'HH:mm:ss'Z'"
};
```

### Mapping Options

| Property | Required | Default | Description |
|----------|----------|---------|-------------|
| `TransactionId` | Yes | -- | Column for the transaction identifier |
| `Amount` | Yes | -- | Column for the transaction amount |
| `Currency` | No | Uses metadata | Column for the ISO 4217 currency code |
| `Status` | No | All `Settled` | Column for the transaction status |
| `TransactionDate` | No | Uses metadata | Column for the transaction date |
| `SettlementDate` | No | -- | Column for the settlement date |
| `Fee` | No | -- | Column for the fee amount |
| `CustomerReference` | No | -- | Column for customer reference (email, order ID) |
| `ProviderReference` | No | -- | Column for the provider-assigned reference |
| `StatusMappings` | No | Enum name parse | Map raw status strings to `NormalisedStatus` |
| `DateFormat` | No | `yyyy-MM-dd` | Date format string for parsing |
| `AmountInMinorUnits` | No | `false` | Divide amounts by 10^DecimalPlaces |
| `MinorUnitDecimalPlaces` | No | `2` | Decimal places for minor unit conversion |
| `HasHeaderRow` | No | `true` | Whether the CSV has a header row |
| `Delimiter` | No | `,` | Field separator character |

## Reporting

### Summary Report

Shows financial totals, match breakdown, health indicator (`Healthy`/`Warning`/`Critical`), and suggested actions:

```csharp
var reportGenerator = new DefaultReportGenerator();
var summary = reportGenerator.GenerateSummary(result);

Console.WriteLine($"Health: {summary.Health}");
Console.WriteLine($"Internal total: {summary.TotalInternalAmount:F2}");
Console.WriteLine($"Settlement total: {summary.TotalSettlementAmount:F2}");
Console.WriteLine($"Variance: {summary.Variance:F2}");
Console.WriteLine($"Total fees: {summary.TotalFees:F2}");
```

### Discrepancy Report

Detailed breakdown by type and severity with suggested remediation actions:

```csharp
var discrepancyReport = reportGenerator.GenerateDiscrepancyReport(result);

Console.WriteLine($"Critical: {discrepancyReport.CriticalCount}");
Console.WriteLine($"High: {discrepancyReport.HighCount}");
Console.WriteLine($"Medium: {discrepancyReport.MediumCount}");
Console.WriteLine($"Low: {discrepancyReport.LowCount}");

foreach (var action in discrepancyReport.SuggestedActions)
{
    Console.WriteLine($"[{action.Priority}] {action.Description}");
}
```

### CSV Export

Exports all reconciliation results (matched, unmatched, discrepancies) to CSV for finance teams:

```csharp
using var csvStream = reportGenerator.ExportToCsv(result);
using var fileStream = File.Create("reconciliation_export.csv");
csvStream.CopyTo(fileStream);
```

## Configuration

```csharp
var options = new ReconcilerOptions
{
    // Minimum confidence for fuzzy matches (0.0 - 1.0)
    FuzzyMatchThreshold = 0.80,        // Default: 0.80

    // Maximum date difference for a match to be valid
    DateTolerance = TimeSpan.FromHours(24),  // Default: 24 hours

    // Maximum absolute amount difference treated as acceptable variance
    AmountVarianceAbsolute = 1.00m,     // Default: 1.00

    // Maximum proportional amount difference (0.01 = 1%)
    AmountVariancePercentage = 0.01m,   // Default: 0.01
};
```

## Project Structure

```
settlement-reconciler/
  src/
    SettlementReconciler.Core/
      Configuration/
        ReconcilerOptions.cs          # Tuning parameters
        SeverityRuleSet.cs            # Discrepancy -> severity mapping
      Matching/
        IMatchingStrategy.cs          # Strategy interface
        ExactIdMatchingStrategy.cs    # Priority 0 — exact ID comparison
        CompositeKeyMatchingStrategy.cs  # Priority 10 — amount + date + reference
        FuzzyMatchingStrategy.cs      # Priority 20 — weighted scoring
        DiscrepancyClassifier.cs      # Classifies discrepancies between matched records
        MatchingEngine.cs             # Orchestrates strategies and builds results
        MatchAttemptResult.cs         # Result of a single match attempt
      Sources/
        IRecordSource.cs              # Source abstraction
        RecordSourceFilter.cs         # Filtering for record sources
      ReconciliationRecord.cs         # Normalised transaction record
      ReconciliationInput.cs          # Input container for a reconciliation run
      ReconciliationResult.cs         # Complete output with matches and metrics
      ReconciliationMetrics.cs        # Aggregate statistics
      ReconciliationRunner.cs         # High-level orchestrator
      ReconciliationMode.cs           # TwoWay / ThreeWay enum
      Discrepancy.cs                  # Single discrepancy with resolution tracking
      DiscrepancyType.cs              # 15 discrepancy categories
      DiscrepancySeverity.cs          # Low / Medium / High / Critical
      DiscrepancyResolution.cs        # Resolution outcomes
      MatchType.cs                    # ExactId / Composite / Fuzzy / Manual
      MatchedRecord.cs                # Successfully matched record pair/triple
      UnmatchedRecord.cs              # Record with no match found
      NormalisedStatus.cs             # Canonical transaction statuses
      RecordSourceType.cs             # Internal / Gateway / Settlement
      DateRange.cs                    # Inclusive date/time range
      Money.cs                        # Amount value type
      ReconciliationAmount.cs         # Amount with currency
    SettlementReconciler.Parsers/
      Csv/
        CsvColumnMapping.cs           # Column mapping configuration
        CsvSettlementParser.cs        # CSV file parser
      ISettlementFileParser.cs        # Parser interface
      SettlementFileMetadata.cs       # File-level metadata
      SettlementFileParseResult.cs    # Parse result with records and errors
    SettlementReconciler.Reporting/
      DefaultReportGenerator.cs       # Summary, discrepancy, and CSV export
      IReconciliationReportGenerator.cs  # Report generator interface
      ReconciliationReport.cs         # Summary report model
      DiscrepancyReport.cs            # Discrepancy-focused report model
      SuggestedActionGenerator.cs     # Generates remediation actions
      SuggestedAction.cs              # Single suggested action
      ActionPriority.cs               # Low / Medium / High / Urgent
      ReconciliationHealth.cs         # Healthy / Warning / Critical
    SettlementReconciler.AspNetCore/
      ServiceCollectionExtensions.cs  # AddSettlementReconciler DI registration
      ReconciliationHealthCheck.cs    # IHealthCheck implementation
  tests/
    SettlementReconciler.Core.Tests/
      ExactIdMatchingTests.cs
      CompositeKeyMatchingTests.cs
      FuzzyMatchingTests.cs
      MatchingEngineTests.cs
    SettlementReconciler.Parsers.Tests/
      CsvParserTests.cs
  samples/
    SettlementReconciler.Sample/
      Program.cs                      # Console sample with two-way reconciliation
  SettlementReconciler.sln
```

## Building

```bash
dotnet build
dotnet test
dotnet run --project samples/SettlementReconciler.Sample
dotnet pack
```

## Blog Context

This library implements patterns discussed across several posts on [olawalelawal.dev](https://olawalelawal.dev):

- **Three Flows Framework** -- reconciliation as the third critical flow in payment systems, alongside collection and disbursement
- **Settlement Files as Source of Truth** -- why settlement files from the bank are the ultimate arbiter of what actually happened
- **Matching Strategies** -- the progression from exact ID matching to composite key to fuzzy weighted scoring, and why you need all three
- **Discrepancy Classification** -- categorising the many ways that internal records, gateway records, and settlement files can disagree

## License

MIT
