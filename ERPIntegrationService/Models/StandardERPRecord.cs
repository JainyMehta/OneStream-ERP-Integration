namespace ERPIntegrationService.Models;

public class StandardERPRecord
{
    // Unique source record identifier.
    public string SourceID { get; set; } = string.Empty;

    // ERP source entity or company code.
    public string Entity { get; set; } = string.Empty;

    // ERP source GL account code.
    public string Account { get; set; } = string.Empty;

    // Standardized financial period.
    public string Period { get; set; } = string.Empty;

    // Target scenario.
    public string Scenario { get; set; } = string.Empty;

    // Source financial currency.
    public string Currency { get; set; } = string.Empty;

    // ERP department or cost center.
    public string Department { get; set; } = string.Empty;

    // Source intercompany partner.
    public string IC { get; set; } = "None";

    // Normalized signed financial amount.
    public decimal Amount { get; set; }
}