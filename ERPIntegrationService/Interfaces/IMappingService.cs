using ERPIntegrationService.Models;

namespace ERPIntegrationService.Interfaces;

public interface IMappingService
{
    IReadOnlyList<StandardERPRecord> Map(
        IReadOnlyList<SourceRecord> sourceRecords,
        MappingProfile profile,
        string entity,
        string scenario,
        string period,
        CancellationToken cancellationToken = default);
}