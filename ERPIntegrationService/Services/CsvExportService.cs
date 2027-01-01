using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using ERPIntegrationService.Interfaces;
using ERPIntegrationService.Models;

namespace ERPIntegrationService.Services;

public class CsvExportService : ICsvExportService
{
    public byte[] Export(
        IReadOnlyList<StandardERPRecord> records,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate input.
        ArgumentNullException.ThrowIfNull(records);

        cancellationToken.ThrowIfCancellationRequested();

        if (records.Count == 0)
        {
            throw new InvalidDataException(
                "No standardized records available for export.");
        }

        // 2. Configure CSV generation.
        var configuration = new CsvConfiguration(
            CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            Delimiter = ",",
            NewLine = "\r\n"
        };

        // 3. Create an in-memory output stream.
        using var memoryStream = new MemoryStream();

        using var writer = new StreamWriter(
            memoryStream,
            new UTF8Encoding(false),
            bufferSize: 1024,
            leaveOpen: true);

        using var csv = new CsvWriter(
            writer, configuration);

        // 4. Write the fixed CSV header.
        csv.WriteField("SourceID");
        csv.WriteField("Entity");
        csv.WriteField("Account");
        csv.WriteField("Period");
        csv.WriteField("Scenario");
        csv.WriteField("Currency");
        csv.WriteField("Department");
        csv.WriteField("IC");
        csv.WriteField("Amount");

        csv.NextRecord();

        // 5. Write each standardized record.
        foreach (var record in records)
        {
            cancellationToken.ThrowIfCancellationRequested();

            csv.WriteField(record.SourceID);
            csv.WriteField(record.Entity);
            csv.WriteField(record.Account);
            csv.WriteField(record.Period);
            csv.WriteField(record.Scenario);
            csv.WriteField(record.Currency);
            csv.WriteField(record.Department);
            csv.WriteField(record.IC);

            csv.WriteField(
                record.Amount.ToString(
                    CultureInfo.InvariantCulture));

            csv.NextRecord();
        }

        // 6. Ensure all content is written to memory.
        csv.Flush();
        writer.Flush();

        cancellationToken.ThrowIfCancellationRequested();

        // 7. Return the generated CSV bytes.
        return memoryStream.ToArray();
    }
}
