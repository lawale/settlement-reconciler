using System.Text;
using SettlementReconciler.Core;
using SettlementReconciler.Parsers;
using SettlementReconciler.Parsers.Csv;

namespace SettlementReconciler.Parsers.Tests;

public sealed class CsvParserTests
{
    #region Shared mappings and metadata

    private static CsvColumnMapping PaystackMapping => new()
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

    private static CsvColumnMapping StripeMapping => new()
    {
        TransactionId = "id",
        Amount = "amount",
        Currency = "currency",
        Status = "status",
        TransactionDate = "created",
        Fee = "fee",
        CustomerReference = "customer",
        AmountInMinorUnits = true,
        MinorUnitDecimalPlaces = 2,
        StatusMappings = new Dictionary<string, NormalisedStatus>
        {
            ["succeeded"] = NormalisedStatus.Settled,
            ["failed"] = NormalisedStatus.Failed,
            ["refunded"] = NormalisedStatus.Refunded,
        },
        DateFormat = "yyyy-MM-dd'T'HH:mm:ss'Z'"
    };

    private static SettlementFileMetadata PaystackMetadata => new()
    {
        Provider = "paystack",
        FileType = "settlement",
        ExpectedDate = new DateOnly(2026, 1, 15),
        ExpectedCurrency = "NGN"
    };

    private static SettlementFileMetadata StripeMetadata => new()
    {
        Provider = "stripe",
        FileType = "settlement",
        ExpectedDate = new DateOnly(2026, 1, 15),
        ExpectedCurrency = "USD"
    };

    #endregion

    #region Helper methods

    private static string PaystackCsvPath =>
        Path.Combine(AppContext.BaseDirectory, "TestData", "paystack_settlement_sample.csv");

    private static string StripeCsvPath =>
        Path.Combine(AppContext.BaseDirectory, "TestData", "stripe_settlement_sample.csv");

    private static Stream OpenTestFile(string path) =>
        new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);

    private static MemoryStream ToStream(string content) =>
        new(Encoding.UTF8.GetBytes(content));

    #endregion

    // ---------------------------------------------------------------
    // 1. CanParse — CSV file returns true
    // ---------------------------------------------------------------
    [Theory]
    [InlineData("settlement.csv")]
    [InlineData("report.CSV")]
    [InlineData("data.Csv")]
    public void CanParse_CsvFile_ReturnsTrue(string fileName)
    {
        var parser = new CsvSettlementParser(PaystackMapping);

        parser.CanParse(fileName).Should().BeTrue();
    }

    // ---------------------------------------------------------------
    // 2. CanParse — non-CSV file returns false
    // ---------------------------------------------------------------
    [Theory]
    [InlineData("report.xlsx")]
    [InlineData("data.json")]
    [InlineData("export.tsv")]
    public void CanParse_NonCsvFile_ReturnsFalse(string fileName)
    {
        var parser = new CsvSettlementParser(PaystackMapping);

        parser.CanParse(fileName).Should().BeFalse();
    }

    // ---------------------------------------------------------------
    // 3. Paystack settlement — parses all records
    // ---------------------------------------------------------------
    [Fact]
    public async Task Paystack_Settlement_Parses_All_Records()
    {
        var parser = new CsvSettlementParser(PaystackMapping);

        await using var stream = OpenTestFile(PaystackCsvPath);
        var result = await parser.ParseAsync(stream, PaystackMetadata);

        result.Records.Should().HaveCount(5);
        result.TotalRecords.Should().Be(5);
        result.Errors.Should().BeEmpty();
        result.SkippedRecords.Should().Be(0);
    }

    // ---------------------------------------------------------------
    // 4. Paystack settlement — maps fields correctly for first record
    // ---------------------------------------------------------------
    [Fact]
    public async Task Paystack_Settlement_Maps_Fields_Correctly()
    {
        var parser = new CsvSettlementParser(PaystackMapping);

        await using var stream = OpenTestFile(PaystackCsvPath);
        var result = await parser.ParseAsync(stream, PaystackMetadata);

        var first = result.Records[0];

        first.TransactionId.Should().Be("TXN_PS_20260101_001");
        first.Amount.Should().Be(15000.00m);
        first.CurrencyCode.Should().Be("NGN");
        first.Status.Should().Be(NormalisedStatus.Settled);
        first.Fee.Should().Be(225.00m);
        first.CustomerReference.Should().Be("ada.okafor@example.com");
        first.Source.Should().Be(RecordSourceType.Settlement);
        first.SourceProvider.Should().Be("paystack");
    }

    // ---------------------------------------------------------------
    // 5. Paystack settlement — maps failed status
    // ---------------------------------------------------------------
    [Fact]
    public async Task Paystack_Settlement_Maps_Failed_Status()
    {
        var parser = new CsvSettlementParser(PaystackMapping);

        await using var stream = OpenTestFile(PaystackCsvPath);
        var result = await parser.ParseAsync(stream, PaystackMetadata);

        // Record index 3 is the fourth data row (TXN_PS_20260101_004, status=failed)
        var failedRecord = result.Records[3];

        failedRecord.TransactionId.Should().Be("TXN_PS_20260101_004");
        failedRecord.Status.Should().Be(NormalisedStatus.Failed);
    }

    // ---------------------------------------------------------------
    // 6. Paystack settlement — maps reversed status
    // ---------------------------------------------------------------
    [Fact]
    public async Task Paystack_Settlement_Maps_Reversed_Status()
    {
        var parser = new CsvSettlementParser(PaystackMapping);

        await using var stream = OpenTestFile(PaystackCsvPath);
        var result = await parser.ParseAsync(stream, PaystackMetadata);

        // Record index 4 is the fifth data row (TXN_PS_20260101_005, status=reversed)
        var reversedRecord = result.Records[4];

        reversedRecord.TransactionId.Should().Be("TXN_PS_20260101_005");
        reversedRecord.Status.Should().Be(NormalisedStatus.Reversed);
    }

    // ---------------------------------------------------------------
    // 7. Stripe settlement — converts minor units to major units
    // ---------------------------------------------------------------
    [Fact]
    public async Task Stripe_Settlement_Converts_Minor_Units()
    {
        var parser = new CsvSettlementParser(StripeMapping);

        await using var stream = OpenTestFile(StripeCsvPath);
        var result = await parser.ParseAsync(stream, StripeMetadata);

        // First row: amount=250000 cents => 2500.00 dollars
        var first = result.Records[0];

        first.TransactionId.Should().Be("ch_3Qx7kL2eZvKYlo2C");
        first.Amount.Should().Be(2500.00m);
        first.CurrencyCode.Should().Be("USD");
        first.Source.Should().Be(RecordSourceType.Settlement);
        first.SourceProvider.Should().Be("stripe");
    }

    // ---------------------------------------------------------------
    // 8. Stripe settlement — maps fee in minor units
    // ---------------------------------------------------------------
    [Fact]
    public async Task Stripe_Settlement_Maps_Fee_In_Minor_Units()
    {
        var parser = new CsvSettlementParser(StripeMapping);

        await using var stream = OpenTestFile(StripeCsvPath);
        var result = await parser.ParseAsync(stream, StripeMetadata);

        // First row: fee=7525 cents => 75.25 dollars
        var first = result.Records[0];

        first.Fee.Should().Be(75.25m);
    }

    // ---------------------------------------------------------------
    // 9. Empty file — returns empty result
    // ---------------------------------------------------------------
    [Fact]
    public async Task Empty_File_Returns_Empty_Result()
    {
        var parser = new CsvSettlementParser(PaystackMapping);

        await using var stream = ToStream(string.Empty);
        var result = await parser.ParseAsync(stream, PaystackMetadata);

        result.Records.Should().BeEmpty();
        result.TotalRecords.Should().Be(0);
        result.SkippedRecords.Should().Be(0);
        result.Errors.Should().BeEmpty();
    }

    // ---------------------------------------------------------------
    // 10. Malformed row — captured as error
    // ---------------------------------------------------------------
    [Fact]
    public async Task Malformed_Row_Captured_As_Error()
    {
        const string csv =
            "reference,amount,currency,status,paidAt,fees,customer_email\n" +
            "TXN_001,NOT_A_NUMBER,NGN,success,2026-01-15,100.00,test@example.com\n";

        var parser = new CsvSettlementParser(PaystackMapping);

        await using var stream = ToStream(csv);
        var result = await parser.ParseAsync(stream, PaystackMetadata);

        result.Records.Should().BeEmpty();
        result.TotalRecords.Should().Be(1);
        result.Errors.Should().HaveCount(1);
        result.Errors[0].LineNumber.Should().Be(2);
        result.Errors[0].RawData.Should().Contain("NOT_A_NUMBER");
    }
}
