using System.Globalization;
using System.Text;
using ERPIntegrationService.Models;
using ERPIntegrationService.Services;
using Xunit;

namespace ERPIntegrationService.Tests.Services;

public class CsvExportServiceTests
{
    private readonly CsvExportService _service = new();

    private const string ExpectedHeader =
        "SourceID,Entity,Account,Period,Scenario," +
        "Currency,Department,IC,Amount";

    // Create a reusable standardized ERP record.
    private static StandardERPRecord CreateRecord()
    {
        return new StandardERPRecord
        {
            SourceID = "DOC001",
            Entity = "IN01",
            Account = "00100100",
            Period = "2026M12",
            Scenario = "Actual",
            Currency = "INR",
            Department = "FIN",
            IC = "None",
            Amount = 50000m
        };
    }

    // Export records and convert bytes into readable text.
    private string ExportText(
        params StandardERPRecord[] records)
    {
        byte[] csvBytes = _service.Export(records);

        return Encoding.UTF8.GetString(csvBytes);
    }

    // Test 01: Complete valid CSV output.
    [Fact]
    public void Export_ValidRecord_ReturnsCorrectCsv()
    {
        var record = CreateRecord();

        string result = ExportText(record);

        string expected =
            ExpectedHeader + "\r\n" +
            "DOC001,IN01,00100100,2026M12," +
            "Actual,INR,FIN,None,50000\r\n";

        Assert.Equal(expected, result);
    }

    // Test 02: Fixed header order.
    [Fact]
    public void Export_Header_PreservesColumnOrder()
    {
        string result = ExportText(CreateRecord());

        string header = result.Split("\r\n")[0];

        Assert.Equal(ExpectedHeader, header);

        Assert.Equal(9, header.Split(',').Length);
    }

    // Test 03: Multiple records.
    [Fact]
    public void Export_MultipleRecords_ExportsAllRecords()
    {
        var first = CreateRecord();
        var second = CreateRecord();

        second.SourceID = "DOC002";
        second.Account = "00400100";
        second.Amount = -50000m;

        string result = ExportText(first, second);

        string expected =
            ExpectedHeader + "\r\n" +
            "DOC001,IN01,00100100,2026M12," +
            "Actual,INR,FIN,None,50000\r\n" +
            "DOC002,IN01,00400100,2026M12," +
            "Actual,INR,FIN,None,-50000\r\n";

        Assert.Equal(expected, result);
    }

    // Test 04: Leading-zero account codes.
    [Fact]
    public void Export_LeadingZeros_PreservesAccount()
    {
        var record = CreateRecord();

        record.Account = "00001234";

        string result = ExportText(record);

        Assert.Contains(",00001234,", result);
    }

    // Test 05: Negative amounts.
    [Fact]
    public void Export_NegativeAmount_PreservesSign()
    {
        var record = CreateRecord();

        record.Amount = -12500m;

        string result = ExportText(record);

        Assert.EndsWith(",-12500\r\n", result);
    }

    // Test 06: Decimal precision.
    [Fact]
    public void Export_DecimalAmount_PreservesPrecision()
    {
        var record = CreateRecord();

        record.Amount = 1250.5678m;

        string result = ExportText(record);

        Assert.EndsWith(",1250.5678\r\n", result);
    }

    // Test 07: Culture-independent numeric output.
    [Fact]
    public void Export_GermanCulture_UsesInvariantAmount()
    {
        CultureInfo originalCulture =
            CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture =
                CultureInfo.GetCultureInfo("de-DE");

            var record = CreateRecord();

            record.Amount = 1250.50m;

            string result = ExportText(record);

            Assert.EndsWith(",1250.50\r\n", result);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    // Test 08: Commas inside values.
    [Fact]
    public void Export_CommaInValue_EscapesCorrectly()
    {
        var record = CreateRecord();

        record.Department = "Sales, Marketing";

        string result = ExportText(record);

        Assert.Contains(
            ",\"Sales, Marketing\",None,", result);
    }

    // Test 09: Double quotes inside values.
    [Fact]
    public void Export_QuotesInValue_EscapesCorrectly()
    {
        var record = CreateRecord();

        record.Department = "Sales \"International\"";

        string result = ExportText(record);

        Assert.Contains(
            ",\"Sales \"\"International\"\"\",None,",
            result);
    }

    // Test 10: Multiline field values.
    [Fact]
    public void Export_MultilineValue_EscapesCorrectly()
    {
        var record = CreateRecord();

        record.Department = "Sales\r\nMarketing";

        string result = ExportText(record);

        Assert.Contains(
            ",\"Sales\r\nMarketing\",None,", result);
    }

    // Test 11: Unicode characters.
    [Fact]
    public void Export_UnicodeValue_PreservesCharacters()
    {
        var record = CreateRecord();

        record.Department = "Finanças";

        string result = ExportText(record);

        Assert.Contains(",Finanças,None,", result);
    }

    // Test 12: UTF-8 without BOM.
    [Fact]
    public void Export_Encoding_DoesNotIncludeBom()
    {
        byte[] result = _service.Export(
            new[] { CreateRecord() });

        byte[] bom = { 0xEF, 0xBB, 0xBF };

        Assert.False(result.AsSpan().StartsWith(bom));

        Assert.Equal((byte)'S', result[0]);
    }

    // Test 13: CRLF line endings.
    [Fact]
    public void Export_LineEndings_UsesCrLf()
    {
        string result = ExportText(CreateRecord());

        string[] lines = result.Split("\r\n");

        Assert.Equal(3, lines.Length);
        Assert.Equal(ExpectedHeader, lines[0]);
        Assert.NotEmpty(lines[1]);
        Assert.Empty(lines[2]);

        string remaining = result.Replace("\r\n", "");

        Assert.DoesNotContain("\n", remaining);
        Assert.DoesNotContain("\r", remaining);
    }

    // Test 14: Empty record collection.
    [Fact]
    public void Export_EmptyRecords_ThrowsException()
    {
        Assert.Throws<InvalidDataException>(() =>
            _service.Export(
                Array.Empty<StandardERPRecord>()));
    }

    // Test 15: Cancellation.
    [Fact]
    public void Export_Cancellation_ThrowsException()
    {
        using var cancellationSource =
            new CancellationTokenSource();

        cancellationSource.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() =>
            _service.Export(
                new[] { CreateRecord() },
                cancellationSource.Token));
    }
}