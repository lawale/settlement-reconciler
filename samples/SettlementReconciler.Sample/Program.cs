using System.Text.Json;
using SettlementReconciler.Core;
using SettlementReconciler.Core.Configuration;
using SettlementReconciler.Core.Matching;
using SettlementReconciler.Parsers;
using SettlementReconciler.Parsers.Csv;
using SettlementReconciler.Reporting;

Console.WriteLine("=== SettlementReconciler Sample ===");
Console.WriteLine();

// --- Step 1: Load internal records from JSON ---
Console.WriteLine("1. Loading internal records...");

var internalJsonPath = Path.Combine(AppContext.BaseDirectory, "SampleData", "internal_records.json");
var internalJson = await File.ReadAllTextAsync(internalJsonPath);
var rawRecords = JsonSerializer.Deserialize<List<InternalPaymentRecord>>(internalJson, new JsonSerializerOptions
{
    PropertyNameCaseInsensitive = true
});

var internalRecords = rawRecords!.Select(r => new ReconciliationRecord
{
    TransactionId = r.TransactionId,
    ProviderReference = r.ProviderReference,
    Amount = r.Amount,
    CurrencyCode = r.CurrencyCode,
    Status = Enum.Parse<NormalisedStatus>(r.Status, ignoreCase: true),
    TransactionDate = r.TransactionDate,
    CustomerReference = r.CustomerReference,
    Fee = r.Fee,
    Source = RecordSourceType.Internal,
    SourceProvider = r.SourceProvider
}).ToList();

Console.WriteLine($"   Loaded {internalRecords.Count} internal records");

// --- Step 2: Parse settlement CSV file ---
Console.WriteLine("2. Parsing settlement file...");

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

var parser = new CsvSettlementParser(paystackMapping);
var settlementPath = Path.Combine(AppContext.BaseDirectory, "SampleData", "settlement_file.csv");

await using var fileStream = File.OpenRead(settlementPath);
var parseResult = await parser.ParseAsync(fileStream, new SettlementFileMetadata
{
    Provider = "Paystack",
    FileType = "settlement",
    ExpectedDate = new DateOnly(2026, 1, 15),
    ExpectedCurrency = "NGN"
});

Console.WriteLine($"   Parsed {parseResult.Records.Count} settlement records ({parseResult.Errors.Count} errors)");

// --- Step 3: Run reconciliation ---
Console.WriteLine("3. Running reconciliation...");

var strategies = new IMatchingStrategy[]
{
    new ExactIdMatchingStrategy(),
    new CompositeKeyMatchingStrategy(TimeSpan.FromHours(24)),
    new FuzzyMatchingStrategy(threshold: 0.80)
};

var options = new ReconcilerOptions
{
    FuzzyMatchThreshold = 0.80,
    DateTolerance = TimeSpan.FromHours(24),
    AmountVarianceAbsolute = 1.00m,
    AmountVariancePercentage = 0.01m
};

var engine = new MatchingEngine(strategies, options);
var runner = new ReconciliationRunner(engine);

var period = new DateRange(
    new DateTimeOffset(2026, 1, 15, 0, 0, 0, TimeSpan.Zero),
    new DateTimeOffset(2026, 1, 15, 23, 59, 59, TimeSpan.Zero));

// Note: We use ProviderReference to match against settlement TransactionId
// The matching engine uses ExactIdMatchingStrategy which checks ProviderReference <-> TransactionId
var result = runner.Reconcile(internalRecords, parseResult.Records, period, "Paystack");

Console.WriteLine($"   Completed in {result.Duration.TotalMilliseconds:F0}ms");
Console.WriteLine();

// --- Step 4: Display results ---
Console.WriteLine("=== Reconciliation Results ===");
Console.WriteLine($"Provider:     {result.Provider}");
Console.WriteLine($"Period:       {result.Period}");
Console.WriteLine($"Match Rate:   {result.Metrics.MatchRate:P1}");
Console.WriteLine();

Console.WriteLine($"--- Match Breakdown ---");
Console.WriteLine($"Fully reconciled:       {result.FullyReconciled.Count}");
Console.WriteLine($"Reconciled w/ variance: {result.ReconciledWithVariance.Count}");
Console.WriteLine($"Unmatched internal:     {result.UnmatchedInternal.Count}");
Console.WriteLine($"Unmatched settlement:   {result.UnmatchedSettlement.Count}");
Console.WriteLine($"Total discrepancies:    {result.Discrepancies.Count}");
Console.WriteLine($"Critical:               {result.Metrics.CriticalDiscrepancyCount}");
Console.WriteLine();

if (result.Discrepancies.Count > 0)
{
    Console.WriteLine("--- Discrepancies ---");
    foreach (var d in result.Discrepancies)
    {
        Console.WriteLine($"  [{d.Severity}] {d.Type}: {d.Description}");
    }
    Console.WriteLine();
}

if (result.UnmatchedInternal.Count > 0)
{
    Console.WriteLine("--- Unmatched Internal Records ---");
    foreach (var u in result.UnmatchedInternal)
    {
        Console.WriteLine($"  {u.Record.TransactionId} ({u.Record.Amount:F2} {u.Record.CurrencyCode}) - {u.Reason}");
    }
    Console.WriteLine();
}

if (result.UnmatchedSettlement.Count > 0)
{
    Console.WriteLine("--- Unmatched Settlement Records (Orphans) ---");
    foreach (var u in result.UnmatchedSettlement)
    {
        Console.WriteLine($"  {u.Record.TransactionId} ({u.Record.Amount:F2} {u.Record.CurrencyCode}) - {u.Reason}");
    }
    Console.WriteLine();
}

// --- Step 5: Generate report ---
Console.WriteLine("4. Generating reports...");

var reportGenerator = new DefaultReportGenerator();
var summaryReport = reportGenerator.GenerateSummary(result);

Console.WriteLine($"   Health:              {summaryReport.Health}");
Console.WriteLine($"   Total internal:      {summaryReport.TotalInternalAmount:F2} NGN");
Console.WriteLine($"   Total settlement:    {summaryReport.TotalSettlementAmount:F2} NGN");
Console.WriteLine($"   Variance:            {summaryReport.Variance:F2} NGN");
Console.WriteLine($"   Total fees:          {summaryReport.TotalFees:F2} NGN");
Console.WriteLine();

if (summaryReport.Actions.Count > 0)
{
    Console.WriteLine("--- Suggested Actions ---");
    foreach (var action in summaryReport.Actions)
    {
        Console.WriteLine($"  [{action.Priority}] {action.Description}");
    }
    Console.WriteLine();
}

// --- Step 6: Export CSV ---
Console.WriteLine("5. Exporting CSV report...");
using var csvStream = reportGenerator.ExportToCsv(result);
var exportPath = Path.Combine(AppContext.BaseDirectory, "reconciliation_report.csv");
await using var outputFile = File.Create(exportPath);
await csvStream.CopyToAsync(outputFile);
Console.WriteLine($"   Exported to: {exportPath}");
Console.WriteLine();
Console.WriteLine("=== Done ===");

// --- Helper record for JSON deserialization ---
record InternalPaymentRecord(
    string TransactionId,
    string? ProviderReference,
    decimal Amount,
    string CurrencyCode,
    string Status,
    DateTimeOffset TransactionDate,
    string? CustomerReference,
    decimal Fee,
    string SourceProvider);
