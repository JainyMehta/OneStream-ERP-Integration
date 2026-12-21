
using ERPIntegrationService.Models;

namespace ERPIntegrationService.Interfaces;

public interface IFileParser
{
    // File format supported by this parser.
    string SupportedFormat { get; }

    // Parse the source file into dynamic ERP source records.
    // The caller owns the stream. The parser must leave it open.
    // RowNumber represents the logical source record position,
    // including the header row where applicable.
    Task<IReadOnlyList<SourceRecord>> ParseAsync(
        Stream fileStream,
        CancellationToken cancellationToken = default);
}
