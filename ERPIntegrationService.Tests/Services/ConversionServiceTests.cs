using System.Text;
using ERPIntegrationService.Factories;
using ERPIntegrationService.Interfaces;
using ERPIntegrationService.Models;
using ERPIntegrationService.Parsers;
using ERPIntegrationService.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Xunit;

namespace ERPIntegrationService.Tests.Services;

public class ConversionServiceTests : IDisposable
{
    private readonly string _rootPath;
    private readonly string _configurationPath;
    private readonly ConversionService _service;

    private const string SourceHeader =
        "BELNR,BUKRS,HKONT,WAERS,KOSTL,VBUND,DMBTR";

    private const string StandardHeader =
        "SourceID,Entity,Account,Period,Scenario," +
        "Currency,Department,IC,Amount";

    private const string ValidCsv =
        SourceHeader + "\r\n" +
        "DOC001,IN01,00100100,INR,FIN,,50000\r\n";

    // Prepare the complete conversion environment.
    public ConversionServiceTests()
    {
        _rootPath = Path.Combine(
            Path.GetTempPath(),
            "ERPIntegrationTests",
            Guid.NewGuid().ToString("N"));

        _configurationPath = Path.Combine(
            _rootPath,
            "Configuration");

        Directory.CreateDirectory(_configurationPath);

        var environment = new TestWebHostEnvironment
        {
            ContentRootPath = _rootPath
        };

        // Use actual production implementations.
        var parserFactory = new ParserFactory(
            new IFileParser[] { new CsvParser() });

        var profileLoader =
            new MappingProfileLoader(environment);

        var mappingService = new MappingService();

        var csvExportService = new CsvExportService();

        _service = new ConversionService(
            parserFactory,
            profileLoader,
            mappingService,
            csvExportService);

        WriteProfile();
    }

    // Create the temporary JSON mapping configuration.
    private void WriteProfile(string fileFormat = "CSV")
    {
        string json = $$"""
        {
          "profileId": "SAP_STANDARD",
          "profileVersion": 1,
          "erpSystem": "SAP",
          "fileFormat": "{{fileFormat}}",
          "columnMappings": {
            "SourceID": "BELNR",
            "Entity": "BUKRS",
            "Account": "HKONT",
            "Currency": "WAERS",
            "Department": "KOSTL",
            "IC": "VBUND",
            "Amount": "DMBTR"
          },
          "defaultValues": {
            "Scenario": "Actual",
            "IC": "None"
          },
          "amountCulture": "en-US"
        }
        """;

        File.WriteAllText(
            Path.Combine(
                _configurationPath,
                "SAP_Standard.json"),
            json);
    }

    // Simulate a file uploaded through an HTTP request.
    private static IFormFile CreateFormFile(
        Stream stream,
        string fileName)
    {
        return new FormFile(
            stream,
            0,
            stream.Length,
            "file",
            fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/octet-stream"
        };
    }

    // Create a reusable conversion request.
    private static ConversionRequest CreateRequest(
        Stream stream,
        string fileName = "SAP_Data.csv")
    {
        return new ConversionRequest
        {
            File = CreateFormFile(stream, fileName),
            ErpSystem = "SAP",
            FileFormat = "CSV",
            Entity = "IN01",
            Scenario = "Actual",
            Period = "2026M12",
            MappingProfile = "SAP_STANDARD",
            OutputFormat = "CSV",
            BatchId = "BATCH001"
        };
    }

    // Create an in-memory CSV file.
    private static MemoryStream CreateStream(
        string content = ValidCsv)
    {
        return new MemoryStream(
            Encoding.UTF8.GetBytes(content));
    }

    // Test 01: Complete SAP conversion.
    [Fact]
    public async Task ConvertAsync_ValidRequest_ReturnsCsv()
    {
        using var stream = CreateStream();

        var request = CreateRequest(stream);

        var result = await _service.ConvertAsync(request);

        string actual =
            Encoding.UTF8.GetString(result.FileContent);

        string expected =
            StandardHeader + "\r\n" +
            "DOC001,IN01,00100100,2026M12," +
            "Actual,INR,FIN,None,50000\r\n";

        Assert.Equal(expected, actual);
        Assert.Equal(1, result.SourceRecordCount);
        Assert.Equal(1, result.ConvertedRecordCount);
    }

    // Test 02: Multiple source records.
    [Fact]
    public async Task ConvertAsync_MultipleRecords_ReturnsAllRecords()
    {
        string source = ValidCsv +
            "DOC002,IN01,00400100,INR,SALES,,-50000\r\n" +
            "DOC003,IN01,00610100,INR,IT,,12500\r\n" +
            "DOC004,IN01,00200100,INR,FIN,,-12500\r\n";

        using var stream = CreateStream(source);

        var result = await _service.ConvertAsync(
            CreateRequest(stream));

        string actual =
            Encoding.UTF8.GetString(result.FileContent);

        string expected =
            StandardHeader + "\r\n" +
            "DOC001,IN01,00100100,2026M12," +
            "Actual,INR,FIN,None,50000\r\n" +
            "DOC002,IN01,00400100,2026M12," +
            "Actual,INR,SALES,None,-50000\r\n" +
            "DOC003,IN01,00610100,2026M12," +
            "Actual,INR,IT,None,12500\r\n" +
            "DOC004,IN01,00200100,2026M12," +
            "Actual,INR,FIN,None,-12500\r\n";

        Assert.Equal(expected, actual);
        Assert.Equal(4, result.SourceRecordCount);
        Assert.Equal(4, result.ConvertedRecordCount);
    }

    // Test 03: Preserve caller-provided BatchId.
    [Fact]
    public async Task ConvertAsync_ProvidedBatchId_PreservesId()
    {
        using var stream = CreateStream();

        var request = CreateRequest(stream);

        request.BatchId = "BATCH_2026_001";

        var result = await _service.ConvertAsync(request);

        Assert.Equal("BATCH_2026_001", result.BatchId);
    }

    // Test 04: Generate BatchId when not provided.
    [Fact]
    public async Task ConvertAsync_MissingBatchId_GeneratesId()
    {
        using var stream = CreateStream();

        var request = CreateRequest(stream);

        request.BatchId = null;

        var result = await _service.ConvertAsync(request);

        Assert.True(
            Guid.TryParseExact(
                result.BatchId, "N", out _));
    }

    // Test 05: Verify output metadata.
    [Fact]
    public async Task ConvertAsync_ValidRequest_ReturnsMetadata()
    {
        using var stream = CreateStream();

        var result = await _service.ConvertAsync(
            CreateRequest(stream));

        Assert.Equal("text/csv", result.ContentType);
        Assert.StartsWith("Converted_", result.FileName);
        Assert.EndsWith(".csv", result.FileName);
        Assert.NotEmpty(result.FileContent);
    }

    // Test 06: Empty uploaded file.
    [Fact]
    public async Task ConvertAsync_EmptyFile_ThrowsException()
    {
        using var stream = CreateStream(string.Empty);

        var request = CreateRequest(stream);

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _service.ConvertAsync(request));
    }

    // Test 07: Missing uploaded file.
    [Fact]
    public async Task ConvertAsync_MissingFile_ThrowsException()
    {
        using var stream = CreateStream();

        var request = CreateRequest(stream);

        request.File = null!;

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _service.ConvertAsync(request));
    }

    // Test 08: Missing mandatory parameter.
    [Fact]
    public async Task ConvertAsync_MissingEntity_ThrowsException()
    {
        using var stream = CreateStream();

        var request = CreateRequest(stream);

        request.Entity = string.Empty;

        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.ConvertAsync(request));
    }

    // Test 09: Unsupported input format.
    [Fact]
    public async Task ConvertAsync_UnsupportedInput_ThrowsException()
    {
        using var stream = CreateStream();

        var request = CreateRequest(
            stream, "SAP_Data.json");

        request.FileFormat = "JSON";

        await Assert.ThrowsAsync<NotSupportedException>(
            () => _service.ConvertAsync(request));
    }

    // Test 10: Unsupported output format.
    [Fact]
    public async Task ConvertAsync_UnsupportedOutput_ThrowsException()
    {
        using var stream = CreateStream();

        var request = CreateRequest(stream);

        request.OutputFormat = "XLSX";

        await Assert.ThrowsAsync<NotSupportedException>(
            () => _service.ConvertAsync(request));
    }

    // Test 11: File extension does not match format.
    [Fact]
    public async Task ConvertAsync_ExtensionMismatch_ThrowsException()
    {
        using var stream = CreateStream();

        var request = CreateRequest(
            stream, "SAP_Data.xlsx");

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _service.ConvertAsync(request));
    }

    // Test 12: Mapping profile does not exist.
    [Fact]
    public async Task ConvertAsync_ProfileNotFound_ThrowsException()
    {
        using var stream = CreateStream();

        var request = CreateRequest(stream);

        request.MappingProfile = "UNKNOWN_PROFILE";

        await Assert.ThrowsAsync<FileNotFoundException>(
            () => _service.ConvertAsync(request));
    }

    // Test 13: ERP system mismatch.
    [Fact]
    public async Task ConvertAsync_ErpMismatch_ThrowsException()
    {
        using var stream = CreateStream();

        var request = CreateRequest(stream);

        request.ErpSystem = "Oracle";

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _service.ConvertAsync(request));
    }

    // Test 14: Mapping profile format mismatch.
    [Fact]
    public async Task ConvertAsync_ProfileFormatMismatch_ThrowsException()
    {
        WriteProfile("XLSX");

        using var stream = CreateStream();

        var request = CreateRequest(stream);

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _service.ConvertAsync(request));
    }

    // Test 15: Invalid financial amount.
    [Fact]
    public async Task ConvertAsync_InvalidAmount_ThrowsException()
    {
        string source = SourceHeader + "\r\n" +
            "DOC001,IN01,00100100,INR,FIN,,ABC\r\n";

        using var stream = CreateStream(source);

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _service.ConvertAsync(
                CreateRequest(stream)));
    }

    // Test 16: Source entity mismatch.
    [Fact]
    public async Task ConvertAsync_EntityMismatch_ThrowsException()
    {
        using var stream = CreateStream();

        var request = CreateRequest(stream);

        request.Entity = "US01";

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _service.ConvertAsync(request));
    }

    // Test 17: Invalid batch identifier.
    [Fact]
    public async Task ConvertAsync_InvalidBatchId_ThrowsException()
    {
        using var stream = CreateStream();

        var request = CreateRequest(stream);

        request.BatchId = "BATCH/001";

        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.ConvertAsync(request));
    }

    // Test 18: Cancellation.
    [Fact]
    public async Task ConvertAsync_Cancellation_ThrowsException()
    {
        using var stream = CreateStream();

        using var cancellationSource =
            new CancellationTokenSource();

        cancellationSource.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _service.ConvertAsync(
                CreateRequest(stream),
                cancellationSource.Token));
    }

    // Clean up temporary configuration files.
    public void Dispose()
    {
        if (Directory.Exists(_rootPath))
        {
            Directory.Delete(_rootPath, true);
        }
    }

    // Simulate the application's hosting environment.
    private sealed class TestWebHostEnvironment
        : IWebHostEnvironment
    {
        public string ApplicationName { get; set; }
            = "ERPIntegrationService.Tests";

        public string EnvironmentName { get; set; }
            = "Development";

        public string ContentRootPath { get; set; }
            = string.Empty;

        public string WebRootPath { get; set; }
            = string.Empty;

        public IFileProvider ContentRootFileProvider { get; set; }
            = new NullFileProvider();

        public IFileProvider WebRootFileProvider { get; set; }
            = new NullFileProvider();
    }
}