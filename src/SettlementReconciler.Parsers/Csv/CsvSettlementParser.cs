using System.Globalization;
using SettlementReconciler.Core;

namespace SettlementReconciler.Parsers.Csv;

/// <summary>
/// Parses CSV settlement files into normalised <see cref="ReconciliationRecord"/> instances.
/// Reads line by line without external CSV library dependencies, handling basic quoted fields,
/// configurable column mappings, date formats, and minor-unit amount conversion.
/// </summary>
public sealed class CsvSettlementParser : ISettlementFileParser
{
    private readonly CsvColumnMapping _mapping;

    /// <summary>
    /// Creates a new <see cref="CsvSettlementParser"/> with the specified column mapping.
    /// </summary>
    /// <param name="mapping">Column mapping configuration for this parser instance.</param>
    public CsvSettlementParser(CsvColumnMapping mapping)
    {
        ArgumentNullException.ThrowIfNull(mapping);
        _mapping = mapping;
    }

    /// <inheritdoc />
    public bool CanParse(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        return fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public async Task<SettlementFileParseResult> ParseAsync(
        Stream file,
        SettlementFileMetadata metadata,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(metadata);

        var records = new List<ReconciliationRecord>();
        var errors = new List<ParseError>();
        var totalRecords = 0;
        var skippedRecords = 0;

        using var reader = new StreamReader(file, leaveOpen: true);

        Dictionary<string, int>? headerMap = null;
        var lineNumber = 0;

        while (await reader.ReadLineAsync(ct).ConfigureAwait(false) is { } line)
        {
            lineNumber++;

            // Parse header row
            if (lineNumber == 1 && _mapping.HasHeaderRow)
            {
                headerMap = BuildHeaderMap(line);
                continue;
            }

            // Skip empty lines
            if (string.IsNullOrWhiteSpace(line))
            {
                skippedRecords++;
                continue;
            }

            totalRecords++;

            try
            {
                var fields = SplitLine(line, _mapping.Delimiter);
                var record = MapRecord(fields, headerMap, metadata, lineNumber);
                records.Add(record);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                errors.Add(new ParseError(lineNumber, ex.Message, line));
            }
        }

        return new SettlementFileParseResult
        {
            Records = records,
            TotalRecords = totalRecords,
            SkippedRecords = skippedRecords,
            Errors = errors
        };
    }

    /// <summary>
    /// Builds a case-insensitive map from header names to column indices.
    /// </summary>
    private Dictionary<string, int> BuildHeaderMap(string headerLine)
    {
        var headers = SplitLine(headerLine, _mapping.Delimiter);
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < headers.Length; i++)
        {
            var header = headers[i].Trim();
            if (!string.IsNullOrEmpty(header))
            {
                map[header] = i;
            }
        }

        return map;
    }

    /// <summary>
    /// Splits a CSV line by the delimiter, handling basic double-quoted fields.
    /// Supports quotes containing delimiters and escaped quotes ("").
    /// </summary>
    internal static string[] SplitLine(string line, char delimiter)
    {
        var fields = new List<string>();
        var current = new System.Text.StringBuilder();
        var inQuotes = false;
        var i = 0;

        while (i < line.Length)
        {
            var ch = line[i];

            if (inQuotes)
            {
                if (ch == '"')
                {
                    // Check for escaped quote ("")
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i += 2;
                        continue;
                    }

                    // End of quoted field
                    inQuotes = false;
                    i++;
                    continue;
                }

                current.Append(ch);
                i++;
            }
            else
            {
                if (ch == '"' && current.Length == 0)
                {
                    // Start of quoted field
                    inQuotes = true;
                    i++;
                    continue;
                }

                if (ch == delimiter)
                {
                    fields.Add(current.ToString());
                    current.Clear();
                    i++;
                    continue;
                }

                current.Append(ch);
                i++;
            }
        }

        // Add the last field
        fields.Add(current.ToString());

        return fields.ToArray();
    }

    /// <summary>
    /// Maps a parsed row of fields into a <see cref="ReconciliationRecord"/> using the column mapping.
    /// </summary>
    private ReconciliationRecord MapRecord(
        string[] fields,
        Dictionary<string, int>? headerMap,
        SettlementFileMetadata metadata,
        int lineNumber)
    {
        var transactionId = GetField(fields, headerMap, _mapping.TransactionId)
            ?? throw new FormatException($"Line {lineNumber}: Missing required field '{_mapping.TransactionId}'.");

        var amountRaw = GetField(fields, headerMap, _mapping.Amount)
            ?? throw new FormatException($"Line {lineNumber}: Missing required field '{_mapping.Amount}'.");

        var amount = ParseAmount(amountRaw, lineNumber);

        var currencyCode = _mapping.Currency is not null
            ? GetField(fields, headerMap, _mapping.Currency) ?? metadata.ExpectedCurrency
            : metadata.ExpectedCurrency;

        var status = ParseStatus(fields, headerMap, lineNumber);

        var transactionDate = ParseTransactionDate(fields, headerMap, metadata, lineNumber);

        var settlementDate = ParseSettlementDate(fields, headerMap);

        var fee = _mapping.Fee is not null
            ? ParseOptionalAmount(GetField(fields, headerMap, _mapping.Fee), lineNumber)
            : null;

        var customerReference = _mapping.CustomerReference is not null
            ? GetField(fields, headerMap, _mapping.CustomerReference)
            : null;

        var providerReference = _mapping.ProviderReference is not null
            ? GetField(fields, headerMap, _mapping.ProviderReference)
            : null;

        // Compute net amount if we have both amount and fee
        decimal? netAmount = fee.HasValue ? amount - fee.Value : null;

        return new ReconciliationRecord
        {
            TransactionId = transactionId.Trim(),
            Amount = amount,
            CurrencyCode = currencyCode.Trim().ToUpperInvariant(),
            Status = status,
            TransactionDate = transactionDate,
            SettlementDate = settlementDate,
            Fee = fee,
            NetAmount = netAmount,
            CustomerReference = customerReference?.Trim(),
            ProviderReference = providerReference?.Trim(),
            Source = RecordSourceType.Settlement,
            SourceProvider = metadata.Provider
        };
    }

    /// <summary>
    /// Retrieves a field value by column name (using header map) or by 0-based index.
    /// </summary>
    private static string? GetField(string[] fields, Dictionary<string, int>? headerMap, string columnNameOrIndex)
    {
        int index;

        if (headerMap is not null && headerMap.TryGetValue(columnNameOrIndex, out var mappedIndex))
        {
            index = mappedIndex;
        }
        else if (int.TryParse(columnNameOrIndex, out var parsedIndex))
        {
            index = parsedIndex;
        }
        else
        {
            return null;
        }

        if (index < 0 || index >= fields.Length)
            return null;

        var value = fields[index].Trim();
        return string.IsNullOrEmpty(value) ? null : value;
    }

    /// <summary>
    /// Parses a required amount field, applying minor-unit conversion if configured.
    /// </summary>
    private decimal ParseAmount(string raw, int lineNumber)
    {
        if (!decimal.TryParse(raw.Trim(), NumberStyles.Number | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value))
        {
            throw new FormatException($"Line {lineNumber}: Unable to parse amount '{raw}'.");
        }

        if (_mapping.AmountInMinorUnits)
        {
            var divisor = (decimal)Math.Pow(10, _mapping.MinorUnitDecimalPlaces);
            value /= divisor;
        }

        return value;
    }

    /// <summary>
    /// Parses an optional amount field (fee), returning null if the field is empty or missing.
    /// </summary>
    private decimal? ParseOptionalAmount(string? raw, int lineNumber)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        if (!decimal.TryParse(raw.Trim(), NumberStyles.Number | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value))
        {
            throw new FormatException($"Line {lineNumber}: Unable to parse fee amount '{raw}'.");
        }

        if (_mapping.AmountInMinorUnits)
        {
            var divisor = (decimal)Math.Pow(10, _mapping.MinorUnitDecimalPlaces);
            value /= divisor;
        }

        return value;
    }

    /// <summary>
    /// Parses the status field using the configured status mappings, or falls back to
    /// enum name parsing. Returns <see cref="NormalisedStatus.Settled"/> if no status column is mapped.
    /// </summary>
    private NormalisedStatus ParseStatus(string[] fields, Dictionary<string, int>? headerMap, int lineNumber)
    {
        if (_mapping.Status is null)
            return NormalisedStatus.Settled;

        var rawStatus = GetField(fields, headerMap, _mapping.Status);
        if (string.IsNullOrWhiteSpace(rawStatus))
            return NormalisedStatus.Unknown;

        rawStatus = rawStatus.Trim();

        // Try custom status mappings first
        if (_mapping.StatusMappings is not null)
        {
            // Try exact match first, then case-insensitive
            if (_mapping.StatusMappings.TryGetValue(rawStatus, out var mapped))
                return mapped;

            var caseInsensitiveMatch = _mapping.StatusMappings
                .FirstOrDefault(kvp => string.Equals(kvp.Key, rawStatus, StringComparison.OrdinalIgnoreCase));

            if (caseInsensitiveMatch.Key is not null)
                return caseInsensitiveMatch.Value;
        }

        // Fall back to enum name parsing
        if (Enum.TryParse<NormalisedStatus>(rawStatus, ignoreCase: true, out var parsed))
            return parsed;

        throw new FormatException($"Line {lineNumber}: Unable to map status '{rawStatus}' to a known value.");
    }

    /// <summary>
    /// Parses the transaction date column, falling back to the metadata expected date
    /// if no transaction date column is configured.
    /// </summary>
    private DateTimeOffset ParseTransactionDate(
        string[] fields,
        Dictionary<string, int>? headerMap,
        SettlementFileMetadata metadata,
        int lineNumber)
    {
        if (_mapping.TransactionDate is null)
        {
            return new DateTimeOffset(metadata.ExpectedDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        }

        var raw = GetField(fields, headerMap, _mapping.TransactionDate);
        if (string.IsNullOrWhiteSpace(raw))
        {
            return new DateTimeOffset(metadata.ExpectedDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        }

        // Try the configured date format first
        if (DateTimeOffset.TryParseExact(
                raw.Trim(),
                _mapping.DateFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AllowWhiteSpaces,
                out var exactResult))
        {
            return exactResult;
        }

        // Try ISO 8601 as a fallback
        if (DateTimeOffset.TryParse(
                raw.Trim(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AllowWhiteSpaces,
                out var generalResult))
        {
            return generalResult;
        }

        throw new FormatException($"Line {lineNumber}: Unable to parse transaction date '{raw}' with format '{_mapping.DateFormat}'.");
    }

    /// <summary>
    /// Parses the optional settlement date column.
    /// </summary>
    private DateOnly? ParseSettlementDate(string[] fields, Dictionary<string, int>? headerMap)
    {
        if (_mapping.SettlementDate is null)
            return null;

        var raw = GetField(fields, headerMap, _mapping.SettlementDate);
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        if (DateOnly.TryParseExact(
                raw.Trim(),
                _mapping.DateFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces,
                out var exactResult))
        {
            return exactResult;
        }

        if (DateOnly.TryParse(raw.Trim(), CultureInfo.InvariantCulture, out var generalResult))
        {
            return generalResult;
        }

        return null;
    }
}
