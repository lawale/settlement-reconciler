namespace SettlementReconciler.Parsers;

/// <summary>
/// Contract for parsing settlement files into normalised reconciliation records.
/// Implementations handle a specific file format (CSV, fixed-width, XML, etc.).
/// </summary>
public interface ISettlementFileParser
{
    /// <summary>
    /// Determines whether this parser can handle the given file based on its name/extension.
    /// </summary>
    /// <param name="fileName">The file name (with extension) to check.</param>
    /// <returns>True if this parser supports the file format.</returns>
    bool CanParse(string fileName);

    /// <summary>
    /// Parses the settlement file stream into a collection of <see cref="SettlementFileParseResult"/>.
    /// </summary>
    /// <param name="file">The file content as a readable stream.</param>
    /// <param name="metadata">Metadata about the settlement file (provider, expected date, etc.).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A result containing parsed records, counts, and any errors encountered.</returns>
    Task<SettlementFileParseResult> ParseAsync(
        Stream file,
        SettlementFileMetadata metadata,
        CancellationToken ct = default);
}
