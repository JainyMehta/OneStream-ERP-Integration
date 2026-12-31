using ERPIntegrationService.Models;
using ERPIntegrationService.Services;
using Xunit;

namespace ERPIntegrationService.Tests.Services;

public class MappingServiceTests
{
    private readonly MappingService _service = new();

    // Create a reusable SAP mapping configuration.
    private static MappingProfile CreateProfile()
    {
        return new MappingProfile
        {
            ProfileId = "SAP_STANDARD",
            ProfileVersion = 1,
            ErpSystem = "SAP",
            FileFormat = "CSV",
            AmountCulture = "en-US",

            ColumnMappings = new(
                StringComparer.OrdinalIgnoreCase)
            {
                ["SourceID"] = "BELNR",
                ["Entity"] = "BUKRS",
                ["Account"] = "HKONT",
                ["Currency"] = "WAERS",
                ["Department"] = "KOSTL",
                ["IC"] = "VBUND",
                ["Amount"] = "DMBTR"
            },

            DefaultValues = new(
                StringComparer.OrdinalIgnoreCase)
            {
                ["Scenario"] = "Actual",
                ["IC"] = "None"
            }
        };
    }

    // Create a reusable synthetic SAP source record.
    private static SourceRecord CreateRecord()
    {
        return new SourceRecord
        {
            RowNumber = 2,

            Fields = new(
                StringComparer.OrdinalIgnoreCase)
            {
                ["BELNR"] = "DOC001",
                ["BUKRS"] = "IN01",
                ["HKONT"] = "00100100",
                ["WAERS"] = "INR",
                ["KOSTL"] = "FIN",
                ["VBUND"] = "",
                ["DMBTR"] = "50000"
            }
        };
    }

    // Helper to execute mapping for a single record.
    private IReadOnlyList<StandardERPRecord> MapRecord(
        SourceRecord record,
        MappingProfile? profile = null)
    {
        return _service.Map(
            new[] { record },
            profile ?? CreateProfile(),
            "IN01",
            "Actual",
            "2026M12");
    }

    // Test 01: Complete valid mapping.
    [Fact]
    public void Map_ValidRecord_ReturnsStandardRecord()
    {
        var record = CreateRecord();

        var result = Assert.Single(MapRecord(record));

        Assert.Equal("DOC001", result.SourceID);
        Assert.Equal("IN01", result.Entity);
        Assert.Equal("00100100", result.Account);
        Assert.Equal("2026M12", result.Period);
        Assert.Equal("Actual", result.Scenario);
        Assert.Equal("INR", result.Currency);
        Assert.Equal("FIN", result.Department);
        Assert.Equal("None", result.IC);
        Assert.Equal(50000m, result.Amount);
    }

    // Test 02: Multiple source records.
    [Fact]
    public void Map_MultipleRecords_ReturnsAllRecords()
    {
        var first = CreateRecord();
        var second = CreateRecord();

        second.RowNumber = 3;
        second.Fields["BELNR"] = "DOC002";
        second.Fields["DMBTR"] = "-50000";

        var results = _service.Map(
            new[] { first, second },
            CreateProfile(),
            "IN01",
            "Actual",
            "2026M12");

        Assert.Equal(2, results.Count);
        Assert.Equal("DOC001", results[0].SourceID);
        Assert.Equal("DOC002", results[1].SourceID);
        Assert.Equal(50000m, results[0].Amount);
        Assert.Equal(-50000m, results[1].Amount);
    }

    // Test 03: Preserve account leading zeros.
    [Fact]
    public void Map_LeadingZeros_PreservesAccount()
    {
        var record = CreateRecord();

        var result = Assert.Single(MapRecord(record));

        Assert.Equal("00100100", result.Account);
    }

    // Test 04: Blank IC uses default.
    [Fact]
    public void Map_BlankIC_UsesDefault()
    {
        var record = CreateRecord();

        record.Fields["VBUND"] = "";

        var result = Assert.Single(MapRecord(record));

        Assert.Equal("None", result.IC);
    }

    // Test 05: Existing IC is preserved.
    [Fact]
    public void Map_ExistingIC_PreservesSourceValue()
    {
        var record = CreateRecord();

        record.Fields["VBUND"] = "US01";

        var result = Assert.Single(MapRecord(record));

        Assert.Equal("US01", result.IC);
    }

    // Test 06: Missing IC column uses default.
    [Fact]
    public void Map_MissingIC_UsesDefault()
    {
        var record = CreateRecord();

        record.Fields.Remove("VBUND");

        var result = Assert.Single(MapRecord(record));

        Assert.Equal("None", result.IC);
    }

    // Test 07: Entity mismatch.
    [Fact]
    public void Map_EntityMismatch_ThrowsException()
    {
        var record = CreateRecord();

        record.Fields["BUKRS"] = "US01";

        Assert.Throws<InvalidDataException>(
            () => MapRecord(record));
    }

    // Test 08: Period mismatch.
    [Fact]
    public void Map_PeriodMismatch_ThrowsException()
    {
        var record = CreateRecord();
        var profile = CreateProfile();

        profile.ColumnMappings["Period"] = "PERIOD";
        record.Fields["PERIOD"] = "2026M11";

        Assert.Throws<InvalidDataException>(
            () => MapRecord(record, profile));
    }

    // Test 09: Scenario mismatch.
    [Fact]
    public void Map_ScenarioMismatch_ThrowsException()
    {
        var record = CreateRecord();
        var profile = CreateProfile();

        profile.ColumnMappings["Scenario"] = "SCENARIO";
        record.Fields["SCENARIO"] = "Forecast";

        Assert.Throws<InvalidDataException>(
            () => MapRecord(record, profile));
    }

    // Test 10: Missing required source column.
    [Fact]
    public void Map_MissingRequiredColumn_ThrowsException()
    {
        var record = CreateRecord();

        record.Fields.Remove("HKONT");

        Assert.Throws<InvalidDataException>(
            () => MapRecord(record));
    }

    // Test 11: Missing required mapping.
    [Fact]
    public void Map_MissingRequiredMapping_ThrowsException()
    {
        var record = CreateRecord();
        var profile = CreateProfile();

        profile.ColumnMappings.Remove("Account");

        Assert.Throws<InvalidDataException>(
            () => MapRecord(record, profile));
    }

    // Test 12: Invalid amount.
    [Fact]
    public void Map_InvalidAmount_ThrowsException()
    {
        var record = CreateRecord();

        record.Fields["DMBTR"] = "ABC";

        Assert.Throws<InvalidDataException>(
            () => MapRecord(record));
    }

    // Test 13: Negative amount.
    [Fact]
    public void Map_NegativeAmount_PreservesSign()
    {
        var record = CreateRecord();

        record.Fields["DMBTR"] = "-50000";

        var result = Assert.Single(MapRecord(record));

        Assert.Equal(-50000m, result.Amount);
    }

    // Test 14: US numeric culture.
    [Fact]
    public void Map_USAmount_ParsesCorrectly()
    {
        var record = CreateRecord();

        record.Fields["DMBTR"] = "1,250.50";

        var result = Assert.Single(MapRecord(record));

        Assert.Equal(1250.50m, result.Amount);
    }

    // Test 15: German numeric culture.
    [Fact]
    public void Map_GermanAmount_ParsesCorrectly()
    {
        var record = CreateRecord();
        var profile = CreateProfile();

        profile.AmountCulture = "de-DE";
        record.Fields["DMBTR"] = "1.250,50";

        var result = Assert.Single(
            MapRecord(record, profile));

        Assert.Equal(1250.50m, result.Amount);
    }

    // Test 16: Empty source records.
    [Fact]
    public void Map_EmptyRecords_ThrowsException()
    {
        Assert.Throws<InvalidDataException>(() =>
            _service.Map(
                Array.Empty<SourceRecord>(),
                CreateProfile(),
                "IN01",
                "Actual",
                "2026M12"));
    }

    // Test 17: Scenario default conflict.
    [Fact]
    public void Map_DefaultScenarioConflict_ThrowsException()
    {
        var record = CreateRecord();
        var profile = CreateProfile();

        profile.DefaultValues["Scenario"] = "Forecast";

        Assert.Throws<InvalidDataException>(
            () => MapRecord(record, profile));
    }

    // Test 18: Cancellation.
    [Fact]
    public void Map_Cancellation_ThrowsException()
    {
        using var cancellationSource =
            new CancellationTokenSource();

        cancellationSource.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() =>
            _service.Map(
                new[] { CreateRecord() },
                CreateProfile(),
                "IN01",
                "Actual",
                "2026M12",
                cancellationSource.Token));
    }
}