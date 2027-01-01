
using System.Text.Json;
using ERPIntegrationService.Models;
using ERPIntegrationService.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Xunit;

namespace ERPIntegrationService.Tests.Services;

public class MappingProfileLoaderTests : IDisposable
{
    private readonly string _rootPath;
    private readonly string _configurationPath;
    private readonly MappingProfileLoader _loader;

    // Constructor: Create an isolated test environment.
    public MappingProfileLoaderTests()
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

        _loader = new MappingProfileLoader(environment);
    }

    // Create a reusable valid mapping profile.
    private static MappingProfile CreateProfile(
        string profileId = "SAP_STANDARD")
    {
        return new MappingProfile
        {
            ProfileId = profileId,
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

    // Write a mapping profile into a temporary JSON file.
    private async Task WriteProfileAsync(
        MappingProfile profile,
        string fileName = "SAP_Standard.json")
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        string json = JsonSerializer.Serialize(
            profile, options);

        await File.WriteAllTextAsync(
            Path.Combine(_configurationPath, fileName),
            json);
    }

    // Test 01: Valid JSON configuration.
    [Fact]
    public async Task LoadAsync_ValidProfile_ReturnsProfile()
    {
        await WriteProfileAsync(CreateProfile());

        var profile = await _loader.LoadAsync(
            "SAP_STANDARD");

        Assert.Equal("SAP_STANDARD", profile.ProfileId);
        Assert.Equal(1, profile.ProfileVersion);
        Assert.Equal("SAP", profile.ErpSystem);
        Assert.Equal("CSV", profile.FileFormat);
        Assert.Equal("en-US", profile.AmountCulture);

        Assert.Equal("HKONT",
            profile.ColumnMappings["Account"]);

        Assert.Equal("Actual",
            profile.DefaultValues["Scenario"]);

        Assert.Equal("None",
            profile.DefaultValues["IC"]);
    }

    // Test 02: Case-insensitive profile ID.
    [Fact]
    public async Task LoadAsync_ProfileId_IgnoresCase()
    {
        await WriteProfileAsync(CreateProfile());

        var profile = await _loader.LoadAsync(
            "sap_standard");

        Assert.Equal("SAP_STANDARD", profile.ProfileId);
    }

    // Test 03: Profile ID is independent of filename.
    [Fact]
    public async Task LoadAsync_DifferentFileName_ReturnsProfile()
    {
        await WriteProfileAsync(
            CreateProfile(),
            "CustomConfiguration.json");

        var profile = await _loader.LoadAsync(
            "SAP_STANDARD");

        Assert.Equal("SAP_STANDARD", profile.ProfileId);
    }

    // Test 04: Case-insensitive dictionaries.
    [Fact]
    public async Task LoadAsync_Dictionaries_IgnoreCase()
    {
        await WriteProfileAsync(CreateProfile());

        var profile = await _loader.LoadAsync(
            "SAP_STANDARD");

        Assert.Equal("HKONT",
            profile.ColumnMappings["account"]);

        Assert.Equal("DMBTR",
            profile.ColumnMappings["AMOUNT"]);

        Assert.Equal("None",
            profile.DefaultValues["ic"]);
    }

    // Test 05: Select correct profile.
    [Fact]
    public async Task LoadAsync_MultipleProfiles_SelectsCorrectProfile()
    {
        await WriteProfileAsync(
            CreateProfile("SAP_STANDARD"),
            "SAP_Standard.json");

        var customProfile = CreateProfile("SAP_CUSTOM");

        customProfile.ColumnMappings["Account"] =
            "GLAccount";

        await WriteProfileAsync(
            customProfile,
            "SAP_Custom.json");

        var profile = await _loader.LoadAsync(
            "SAP_CUSTOM");

        Assert.Equal("SAP_CUSTOM", profile.ProfileId);

        Assert.Equal("GLAccount",
            profile.ColumnMappings["Account"]);
    }

    // Test 06: Missing configuration directory.
    [Fact]
    public async Task LoadAsync_MissingDirectory_ThrowsException()
    {
        Directory.Delete(_configurationPath, true);

        await Assert.ThrowsAsync<DirectoryNotFoundException>(
            () => _loader.LoadAsync("SAP_STANDARD"));
    }

    // Test 07: Requested profile does not exist.
    [Fact]
    public async Task LoadAsync_ProfileNotFound_ThrowsException()
    {
        await WriteProfileAsync(CreateProfile());

        await Assert.ThrowsAsync<FileNotFoundException>(
            () => _loader.LoadAsync("ORACLE_STANDARD"));
    }

    // Test 08: Invalid JSON structure.
    [Fact]
    public async Task LoadAsync_MalformedJson_ThrowsException()
    {
        await File.WriteAllTextAsync(
            Path.Combine(
                _configurationPath,
                "Invalid.json"),
            "{ invalid json }");

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _loader.LoadAsync("SAP_STANDARD"));
    }

    // Test 09: Duplicate profile IDs.
    [Fact]
    public async Task LoadAsync_DuplicateProfileIds_ThrowsException()
    {
        await WriteProfileAsync(
            CreateProfile(),
            "Profile1.json");

        await WriteProfileAsync(
            CreateProfile("sap_standard"),
            "Profile2.json");

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _loader.LoadAsync("SAP_STANDARD"));
    }

    // Test 10: Duplicate JSON properties.
    [Fact]
    public async Task LoadAsync_DuplicateProperties_ThrowsException()
    {
        string json = """
        {
          "profileId": "SAP_STANDARD",
          "columnMappings": {
            "Account": "HKONT",
            "account": "GLAccount"
          }
        }
        """;

        await File.WriteAllTextAsync(
            Path.Combine(
                _configurationPath,
                "Duplicate.json"),
            json);

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _loader.LoadAsync("SAP_STANDARD"));
    }

    // Test 11: Missing required mapping.
    [Fact]
    public async Task LoadAsync_MissingRequiredMapping_ThrowsException()
    {
        var profile = CreateProfile();

        profile.ColumnMappings.Remove("Account");

        await WriteProfileAsync(profile);

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _loader.LoadAsync("SAP_STANDARD"));
    }

    // Test 12: Invalid profile metadata.
    [Fact]
    public async Task LoadAsync_InvalidMetadata_ThrowsException()
    {
        var profile = CreateProfile();

        profile.ProfileVersion = 0;

        await WriteProfileAsync(profile);

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _loader.LoadAsync("SAP_STANDARD"));
    }

    // Test 13: Invalid amount culture.
    [Fact]
    public async Task LoadAsync_InvalidCulture_ThrowsException()
    {
        var profile = CreateProfile();

        profile.AmountCulture = "invalid@culture!";

        await WriteProfileAsync(profile);

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _loader.LoadAsync("SAP_STANDARD"));
    }

    // Test 14: Empty requested profile ID.
    [Fact]
    public async Task LoadAsync_EmptyProfileId_ThrowsException()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _loader.LoadAsync(string.Empty));
    }

    // Test 15: Cancellation.
    [Fact]
    public async Task LoadAsync_Cancellation_ThrowsException()
    {
        using var cancellationSource =
            new CancellationTokenSource();

        cancellationSource.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _loader.LoadAsync(
                "SAP_STANDARD",
                cancellationSource.Token));
    }

    // Remove temporary files after each test.
    public void Dispose()
    {
        if (Directory.Exists(_rootPath))
        {
            Directory.Delete(_rootPath, true);
        }
    }

    // Simulate the ASP.NET Core hosting environment.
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