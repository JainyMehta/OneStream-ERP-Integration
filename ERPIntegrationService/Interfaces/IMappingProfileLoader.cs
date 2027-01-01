using ERPIntegrationService.Models;

namespace ERPIntegrationService.Interfaces;

public interface IMappingProfileLoader
{
    Task<MappingProfile> LoadAsync(
        string profileId,
        CancellationToken cancellationToken = default);
}