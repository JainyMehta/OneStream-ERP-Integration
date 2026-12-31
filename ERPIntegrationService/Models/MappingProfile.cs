namespace ERPIntegrationService.Models;

public class MappingProfile
{
    // Unique identifier of the mapping configuration.
    public string ProfileId { get; set; } = string.Empty;

    // Version of the mapping configuration.
    public int ProfileVersion { get; set; } = 1;

    // ERP system associated with this profile.
    public string ErpSystem { get; set; } = string.Empty;

    // Source file format supported by this profile.
    public string FileFormat { get; set; } = string.Empty;

    // Standard field name -> Original ERP column name.
    public Dictionary<string, string> ColumnMappings { get; set; }
        = new(StringComparer.OrdinalIgnoreCase);

    // Standard field name -> Default value.
    public Dictionary<string, string> DefaultValues { get; set; }
        = new(StringComparer.OrdinalIgnoreCase);

    // Culture used when parsing financial amounts.
    public string AmountCulture { get; set; } = "en-US";
}