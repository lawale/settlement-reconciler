using SettlementReconciler.Core;

namespace SettlementReconciler.Parsers;

/// <summary>
/// The result of parsing a settlement file, including all successfully parsed records,
/// counts, and any errors encountered during parsing.
/// </summary>
public sealed class SettlementFileParseResult
{
    /// <summary>
    /// Successfully parsed reconciliation records.
    /// </summary>
    public required List<ReconciliationRecord> Records { get; init; }

    /// <summary>
    /// Total number of data rows encountered in the file (excluding header).
    /// </summary>
    public required int TotalRecords { get; init; }

    /// <summary>
    /// Number of rows that were skipped (e.g. empty rows).
    /// </summary>
    public required int SkippedRecords { get; init; }

    /// <summary>
    /// Errors encountered during parsing. Each error includes the line number
    /// and a description of what went wrong.
    /// </summary>
    public required List<ParseError> Errors { get; init; }
}

/// <summary>
/// Describes a single parsing error encountered while processing a settlement file row.
/// </summary>
/// <param name="LineNumber">The 1-based line number in the file where the error occurred.</param>
/// <param name="Message">A human-readable description of the error.</param>
/// <param name="RawData">The raw line content that caused the error, if available.</param>
public sealed record ParseError(int LineNumber, string Message, string? RawData = null);
