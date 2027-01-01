using System.Globalization;
using System.Text.Json;
using ERPIntegrationService.Interfaces;
using ERPIntegrationService.Models;

namespace ERPIntegrationService.Services;

public class MappingProfileLoader : IMappingProfileLoader
{
    private readonly IWebHostEnvironment _environment;

    public MappingProfileLoader(
        IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public async Task<MappingProfile> LoadAsync(
        string profileId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileId);

        cancellationToken.ThrowIfCancellationRequested();

        // 1. Locate the configuration directory.
        string configurationPath = Path.Combine(
            _environment.ContentRootPath,
            "Configuration");

        if (!Directory.Exists(configurationPath))
        {
            throw new DirectoryNotFoundException(
                "Mapping configuration directory not found.");
        }

        // 2. Find the requested mapping profile.
        MappingProfile? selectedProfile = null;

        foreach (string filePath in Directory.EnumerateFiles(
            configurationPath, "*.json"))
        {
            cancellationToken.ThrowIfCancellationRequested();

            string json = await File.ReadAllTextAsync(
                filePath,
                cancellationToken);

            MappingProfile profile = DeserializeProfile(json);

            if (!string.Equals(
                profile.ProfileId,
                profileId,
                StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (selectedProfile != null)
            {
                throw new InvalidDataException(
                    "Duplicate mapping profile ID found.");
            }

            selectedProfile = profile;
        }

        // 3. Ensure the requested profile exists.
        if (selectedProfile == null)
        {
            throw new FileNotFoundException(
                "Requested mapping profile not found.");
        }

        // 4. Validate the selected configuration.
        ValidateProfile(selectedProfile);

        return selectedProfile;
    }

    private static MappingProfile DeserializeProfile(
        string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);

            ValidateUniqueProperties(document.RootElement);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var profile = JsonSerializer.Deserialize<MappingProfile>(
                json, options);

            if (profile == null)
            {
                throw new InvalidDataException(
                    "Mapping profile is empty.");
            }

            return profile;
        }
        catch (JsonException)
        {
            throw new InvalidDataException(
                "Invalid mapping profile JSON.");
        }
    }

    private static void ValidateUniqueProperties(
        JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name))
                {
                    throw new InvalidDataException(
                        "Duplicate JSON property found.");
                }

                ValidateUniqueProperties(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                ValidateUniqueProperties(item);
            }
        }
    }

    private static void ValidateProfile(
        MappingProfile profile)
    {
        if (string.IsNullOrWhiteSpace(profile.ProfileId)
            || string.IsNullOrWhiteSpace(profile.ErpSystem)
            || string.IsNullOrWhiteSpace(profile.FileFormat)
            || profile.ProfileVersion < 1)
        {
            throw new InvalidDataException(
                "Mapping profile metadata is invalid.");
        }

        if (profile.ColumnMappings == null
            || profile.ColumnMappings.Count == 0
            || profile.DefaultValues == null)
        {
            throw new InvalidDataException(
                "Mapping profile configuration is invalid.");
        }

        // Preserve case-insensitive dictionary behavior
        // after JSON deserialization.
        profile.ColumnMappings = new Dictionary<string, string>(
            profile.ColumnMappings,
            StringComparer.OrdinalIgnoreCase);

        profile.DefaultValues = new Dictionary<string, string>(
            profile.DefaultValues,
            StringComparer.OrdinalIgnoreCase);

        string[] requiredFields =
        {
            "SourceID",
            "Entity",
            "Account",
            "Currency",
            "Department",
            "Amount"
        };

        foreach (string field in requiredFields)
        {
            if (!profile.ColumnMappings.TryGetValue(
                field, out string? sourceColumn)
                || string.IsNullOrWhiteSpace(sourceColumn))
            {
                throw new InvalidDataException(
                    $"Missing required mapping for '{field}'.");
            }
        }

        if (string.IsNullOrWhiteSpace(profile.AmountCulture))
        {
            throw new InvalidDataException(
                "Amount culture is missing.");
        }

        try
        {
            CultureInfo.GetCultureInfo(profile.AmountCulture);
        }
        catch (CultureNotFoundException)
        {
            throw new InvalidDataException(
                "Invalid amount culture in mapping profile.");
        }
    }
}