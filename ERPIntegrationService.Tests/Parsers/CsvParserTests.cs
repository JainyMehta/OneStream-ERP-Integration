using System.Text;
using ERPIntegrationService.Parsers;
using Xunit;

namespace ERPIntegrationService.Tests.Parsers;

public class CsvParserTests
{
    private readonly CsvParser _parser = new();

    // Helper method to simulate an uploaded CSV file.
    private static MemoryStream CreateStream(string content)
    {
        return new MemoryStream(
            Encoding.UTF8.GetBytes(content));
    }

    // Test 01: Valid CSV
    [Fact]
    public async Task ParseAsync_ValidCsv_ReturnsRecords()
    {
        using var stream = CreateStream(
            "DocumentNumber,GLAccount,Amount\n" +
            "DOC001,100100,50000\n" +
            "DOC002,400100,-50000");

        var records = await _parser.ParseAsync(stream);

        Assert.Equal(2, records.Count);

        Assert.Equal(2, records[0].RowNumber);
        Assert.Equal(3, records[1].RowNumber);

        Assert.Equal("DOC001",
            records[0].GetValue("DocumentNumber"));

        Assert.Equal("50000",
            records[0].GetValue("Amount"));

        Assert.Equal("-50000",
            records[1].GetValue("Amount"));
    }

    // Test 02: Empty CSV
    [Fact]
    public async Task ParseAsync_EmptyCsv_ThrowsException()
    {
        using var stream = CreateStream(string.Empty);

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _parser.ParseAsync(stream));
    }

    // Test 03: Header-only CSV
    [Fact]
    public async Task ParseAsync_HeaderOnly_ThrowsException()
    {
        using var stream = CreateStream(
            "DocumentNumber,GLAccount,Amount");

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _parser.ParseAsync(stream));
    }

    // Test 04: Duplicate headers
    [Fact]
    public async Task ParseAsync_DuplicateHeaders_ThrowsException()
    {
        using var stream = CreateStream(
            "Account,account,Amount\n" +
            "100100,400100,50000");

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _parser.ParseAsync(stream));
    }

    // Test 05: Empty column header
    [Fact]
    public async Task ParseAsync_EmptyHeader_ThrowsException()
    {
        using var stream = CreateStream(
            "DocumentNumber,,Amount\n" +
            "DOC001,100100,50000");

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _parser.ParseAsync(stream));
    }

    // Test 06: Preserve leading zeros
    [Fact]
    public async Task ParseAsync_LeadingZeros_PreservesValues()
    {
        using var stream = CreateStream(
            "DocumentNumber,GLAccount,Amount\n" +
            "DOC001,00100100,50000");

        var records = await _parser.ParseAsync(stream);

        Assert.Single(records);

        Assert.Equal("00100100",
            records[0].GetValue("GLAccount"));
    }

    // Test 07: Quoted commas
    [Fact]
    public async Task ParseAsync_QuotedCommas_ParsesCorrectly()
    {
        using var stream = CreateStream(
            "DocumentNumber,Description,Amount\n" +
            "DOC001,\"Office, Equipment\",50000");

        var records = await _parser.ParseAsync(stream);

        Assert.Single(records);

        Assert.Equal("Office, Equipment",
            records[0].GetValue("Description"));
    }

    // Test 08: Quoted multiline values
    [Fact]
    public async Task ParseAsync_MultilineValue_ParsesCorrectly()
    {
        using var stream = CreateStream(
            "DocumentNumber,Description,Amount\n" +
            "DOC001,\"Office\nEquipment\",50000\n" +
            "DOC002,Services,25000");

        var records = await _parser.ParseAsync(stream);

        Assert.Equal(2, records.Count);

        Assert.Equal("Office\nEquipment",
            records[0].GetValue("Description"));

        Assert.Equal(2, records[0].RowNumber);
        Assert.Equal(3, records[1].RowNumber);
    }

    // Test 09: Inconsistent column counts
    [Fact]
    public async Task ParseAsync_InconsistentColumns_ThrowsException()
    {
        using var stream = CreateStream(
            "DocumentNumber,GLAccount,Amount\n" +
            "DOC001,100100,50000\n" +
            "DOC002,400100");

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _parser.ParseAsync(stream));
    }

    // Test 10: Malformed quoting
    [Fact]
    public async Task ParseAsync_MalformedQuotes_ThrowsException()
    {
        using var stream = CreateStream(
            "DocumentNumber,Description,Amount\n" +
            "DOC001,Office\"Equipment,50000");

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _parser.ParseAsync(stream));
    }

    // Test 11: Ignore blank lines
    [Fact]
    public async Task ParseAsync_BlankLines_IgnoresBlankLines()
    {
        using var stream = CreateStream(
            "DocumentNumber,GLAccount,Amount\n" +
            "\n" +
            "DOC001,100100,50000\n" +
            "\n" +
            "DOC002,400100,-50000\n");

        var records = await _parser.ParseAsync(stream);

        Assert.Equal(2, records.Count);

        Assert.Equal(2, records[0].RowNumber);
        Assert.Equal(3, records[1].RowNumber);
    }

    // Test 12: Cancellation
    [Fact]
    public async Task ParseAsync_Cancellation_ThrowsException()
    {
        using var stream = CreateStream(
            "DocumentNumber,Amount\n" +
            "DOC001,50000");

        using var cancellationSource =
            new CancellationTokenSource();

        cancellationSource.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _parser.ParseAsync(
                stream,
                cancellationSource.Token));
    }

    // Test 13: Stream ownership
    [Fact]
    public async Task ParseAsync_LeavesOriginalStreamOpen()
    {
        using var stream = CreateStream(
            "DocumentNumber,Amount\n" +
            "DOC001,50000");

        await _parser.ParseAsync(stream);

        Assert.True(stream.CanRead);

        stream.Position = 0;

        Assert.NotEqual(-1, stream.ReadByte());
    }
}