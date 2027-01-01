using ERPIntegrationService.Factories;
using ERPIntegrationService.Interfaces;
using ERPIntegrationService.Models;
using ERPIntegrationService.Parsers;
using Xunit;

namespace ERPIntegrationService.Tests.Factories;

public class ParserFactoryTests
{
    // Test 01: Return the registered CSV parser.
    [Fact]
    public void GetParser_CsvFormat_ReturnsCsvParser()
    {
        var parser = new CsvParser();

        var factory = new ParserFactory(
            new IFileParser[] { parser });

        var result = factory.GetParser("CSV");

        Assert.Same(parser, result);
    }

    // Test 02: Format lookup is case-insensitive.
    [Fact]
    public void GetParser_LowercaseFormat_ReturnsCsvParser()
    {
        var factory = new ParserFactory(
            new IFileParser[] { new CsvParser() });

        var result = factory.GetParser("csv");

        Assert.IsType<CsvParser>(result);
    }

    // Test 03: Ignore surrounding spaces.
    [Fact]
    public void GetParser_FormatWithSpaces_ReturnsCsvParser()
    {
        var factory = new ParserFactory(
            new IFileParser[] { new CsvParser() });

        var result = factory.GetParser(" CSV ");

        Assert.IsType<CsvParser>(result);
    }

    // Test 04: Unsupported file format.
    [Fact]
    public void GetParser_UnsupportedFormat_ThrowsException()
    {
        var factory = new ParserFactory(
            new IFileParser[] { new CsvParser() });

        Assert.Throws<NotSupportedException>(
            () => factory.GetParser("PDF"));
    }

    // Test 05: Empty file format.
    [Fact]
    public void GetParser_EmptyFormat_ThrowsException()
    {
        var factory = new ParserFactory(
            new IFileParser[] { new CsvParser() });

        Assert.Throws<ArgumentException>(
            () => factory.GetParser(string.Empty));
    }

    // Test 06: Select from multiple registered parsers.
    [Fact]
    public void GetParser_MultipleParsers_ReturnsCorrectParser()
    {
        var csvParser = new CsvParser();
        var excelParser = new TestParser("XLSX");
        var jsonParser = new TestParser("JSON");

        var factory = new ParserFactory(
            new IFileParser[]
            {
                csvParser,
                excelParser,
                jsonParser
            });

        Assert.Same(
            csvParser, factory.GetParser("CSV"));

        Assert.Same(
            excelParser, factory.GetParser("XLSX"));

        Assert.Same(
            jsonParser, factory.GetParser("JSON"));
    }

    // Test 07: Prevent duplicate registrations.
    [Fact]
    public void Constructor_DuplicateFormats_ThrowsException()
    {
        var parsers = new IFileParser[]
        {
            new CsvParser(),
            new TestParser("csv")
        };

        Assert.Throws<InvalidOperationException>(
            () => new ParserFactory(parsers));
    }

    // Test 08: Invalid parser configuration.
    [Fact]
    public void Constructor_InvalidFormat_ThrowsException()
    {
        var parsers = new IFileParser[]
        {
            new TestParser(string.Empty)
        };

        Assert.Throws<InvalidOperationException>(
            () => new ParserFactory(parsers));
    }

    // Simulate future parser implementations.
    private sealed class TestParser : IFileParser
    {
        public string SupportedFormat { get; }

        public TestParser(string supportedFormat)
        {
            SupportedFormat = supportedFormat;
        }

        public Task<IReadOnlyList<SourceRecord>> ParseAsync(
            Stream fileStream,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }
}