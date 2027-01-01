using ERPIntegrationService.Models;

namespace ERPIntegrationService.Interfaces;

public interface IConversionService
{
    Task<ConversionResult> ConvertAsync(
        ConversionRequest request,
        CancellationToken cancellationToken = default);
}