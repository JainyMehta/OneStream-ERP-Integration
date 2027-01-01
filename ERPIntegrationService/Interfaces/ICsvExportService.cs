using ERPIntegrationService.Models;

namespace ERPIntegrationService.Interfaces;

public interface ICsvExportService
{
    byte[] Export(
        IReadOnlyList<StandardERPRecord> records,
        CancellationToken cancellationToken = default);
}