using SettlementReconciler.Core;

namespace SettlementReconciler.Parsers.Csv;

/// <summary>
/// Configures how columns in a CSV settlement file map to <see cref="ReconciliationRecord"/> fields.
/// Each property holds the column header name (or 0-based index as a string for header-less files)
/// for the corresponding record field.
/// </summary>
public sealed class CsvColumnMapping
{
    // --- Required mappings ---

    /// <summary>
    /// Column name (or index) that contains the transaction identifier.
    /// </summary>
    public required string TransactionId { get; init; }

    /// <summary>
    /// Column name (or index) that contains the transaction amount.
    /// </summary>
    public required string Amount { get; init; }

    // --- Optional mappings ---

    /// <summary>
    /// Column name (or index) that contains the ISO 4217 currency code.
    /// When null, the <see cref="SettlementFileMetadata.ExpectedCurrency"/> is used.
    /// </summary>
    public string? Currency { get; init; }

    /// <summary>
    /// Column name (or index) that contains the transaction status.
    /// When null, all records are assumed to have <see cref="NormalisedStatus.Settled"/>.
    /// </summary>
    public string? Status { get; init; }

    /// <summary>
    /// Column name (or index) that contains the transaction date.
    /// When null, the <see cref="SettlementFileMetadata.ExpectedDate"/> is used as the transaction date.
    /// </summary>
    public string? TransactionDate { get; init; }

    /// <summary>
    /// Column name (or index) that contains the settlement date.
    /// </summary>
    public string? SettlementDate { get; init; }

    /// <summary>
    /// Column name (or index) that contains the fee amount.
    /// </summary>
    public string? Fee { get; init; }

    /// <summary>
    /// Column name (or index) that contains the customer reference (e.g. email, order ID).
    /// </summary>
    public string? CustomerReference { get; init; }

    /// <summary>
    /// Column name (or index) that contains the provider-assigned reference.
    /// </summary>
    public string? ProviderReference { get; init; }

    // --- Parsing configuration ---

    /// <summary>
    /// Maps raw status strings from the CSV to <see cref="NormalisedStatus"/> values.
    /// When null, the raw value is parsed as the enum name (case-insensitive).
    /// </summary>
    public Dictionary<string, NormalisedStatus>? StatusMappings { get; init; }

    /// <summary>
    /// The date format string used to parse date values. Default: "yyyy-MM-dd".
    /// </summary>
    public string DateFormat { get; init; } = "yyyy-MM-dd";

    /// <summary>
    /// When true, amount and fee values are in minor units (e.g. cents) and will be
    /// divided by 10^<see cref="MinorUnitDecimalPlaces"/> to produce the decimal value.
    /// Default: false.
    /// </summary>
    public bool AmountInMinorUnits { get; init; }

    /// <summary>
    /// Number of decimal places for minor unit conversion. Default: 2 (i.e. divide by 100).
    /// Only used when <see cref="AmountInMinorUnits"/> is true.
    /// </summary>
    public int MinorUnitDecimalPlaces { get; init; } = 2;

    /// <summary>
    /// Whether the CSV file has a header row. Default: true.
    /// </summary>
    public bool HasHeaderRow { get; init; } = true;

    /// <summary>
    /// The delimiter character used to separate fields. Default: ',' (comma).
    /// </summary>
    public char Delimiter { get; init; } = ',';
}
