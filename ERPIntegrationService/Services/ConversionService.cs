using ERPIntegrationService.Interfaces;
using ERPIntegrationService.Models;

namespace ERPIntegrationService.Services;

public class ConversionService : IConversionService
{
    private readonly IParserFactory _parserFactory;
    private readonly IMappingProfileLoader _profileLoader;
    private readonly IMappingService _mappingService;
    private readonly ICsvExportService _csvExportService;

    public ConversionService(
        IParserFactory parserFactory,
        IMappingProfileLoader profileLoader,
        IMappingService mappingService,
        ICsvExportService csvExportService)
    {
        _parserFactory = parserFactory;
        _profileLoader = profileLoader;
        _mappingService = mappingService;
        _csvExportService = csvExportService;
    }

    public async Task<ConversionResult> ConvertAsync(
        ConversionRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate the conversion request.
        ArgumentNullException.ThrowIfNull(request);

        cancellationToken.ThrowIfCancellationRequested();

        ValidateRequest(request);

        // 2. Resolve the batch ID.
        string batchId = string.IsNullOrWhiteSpace(request.BatchId)
            ? Guid.NewGuid().ToString("N")
            : request.BatchId.Trim();

        // 3. Select the appropriate file parser.
        IFileParser parser = _parserFactory.GetParser(
            request.FileFormat);

        // 4. Load the requested mapping profile.
        MappingProfile profile = await _profileLoader.LoadAsync(
            request.MappingProfile,
            cancellationToken);

        // 5. Verify profile compatibility.
        ValidateProfileCompatibility(request, profile);

        // 6. Read the uploaded ERP file.
        using var fileStream = request.File.OpenReadStream();

        IReadOnlyList<SourceRecord> sourceRecords =
            await parser.ParseAsync(
                fileStream,
                cancellationToken);

        // 7. Convert raw records into standardized records.
        IReadOnlyList<StandardERPRecord> standardRecords =
            _mappingService.Map(
                sourceRecords,
                profile,
                request.Entity,
                request.Scenario,
                request.Period,
                cancellationToken);

        // 8. Generate the standardized CSV file.
        byte[] csvBytes = _csvExportService.Export(
            standardRecords,
            cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        // 9. Prepare and return the conversion result.
        return new ConversionResult
        {
            BatchId = batchId,
            FileName = $"Converted_{Guid.NewGuid():N}.csv",
            ContentType = "text/csv",
            FileContent = csvBytes,
            SourceRecordCount = sourceRecords.Count,
            ConvertedRecordCount = standardRecords.Count
        };
    }

    private static void ValidateRequest(
        ConversionRequest request)
    {
        if (request.File == null || request.File.Length == 0)
        {
            throw new InvalidDataException(
                "The uploaded file is missing or empty.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(
            request.ErpSystem);

        ArgumentException.ThrowIfNullOrWhiteSpace(
            request.FileFormat);

        ArgumentException.ThrowIfNullOrWhiteSpace(
            request.Entity);

        ArgumentException.ThrowIfNullOrWhiteSpace(
            request.Scenario);

        ArgumentException.ThrowIfNullOrWhiteSpace(
            request.Period);

        ArgumentException.ThrowIfNullOrWhiteSpace(
            request.MappingProfile);

        ArgumentException.ThrowIfNullOrWhiteSpace(
            request.OutputFormat);

        if (!string.Equals(
            request.OutputFormat.Trim(),
            "CSV",
            StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException(
                "Only CSV output is currently supported.");
        }

        string expectedExtension =
            "." + request.FileFormat.Trim();

        string actualExtension =
            Path.GetExtension(request.File.FileName);

        if (!string.Equals(
            expectedExtension,
            actualExtension,
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                "The uploaded file extension does not " +
                "match the selected file format.");
        }

        if (!string.IsNullOrWhiteSpace(request.BatchId))
        {
            string batchId = request.BatchId.Trim();

            if (batchId.Length > 100 ||
                batchId.Any(c =>
                    !char.IsAsciiLetterOrDigit(c) &&
                    c != '-' && c != '_'))
            {
                throw new ArgumentException(
                    "The batch ID contains invalid characters " +
                    "or exceeds the maximum allowed length.");
            }
        }
    }

    private static void ValidateProfileCompatibility(
        ConversionRequest request,
        MappingProfile profile)
    {
        if (!string.Equals(
            request.ErpSystem.Trim(),
            profile.ErpSystem,
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                "The selected mapping profile is not " +
                "compatible with the requested ERP system.");
        }

        if (!string.Equals(
            request.FileFormat.Trim(),
            profile.FileFormat,
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                "The selected mapping profile is not " +
                "compatible with the requested file format.");
        }
    }
}