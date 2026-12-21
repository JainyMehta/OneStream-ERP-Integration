using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using ERPIntegrationService.Interfaces;
using ERPIntegrationService.Models;

namespace ERPIntegrationService.Parsers;

public class CsvParser : IFileParser
{
    public string SupportedFormat => "CSV";

    public async Task<IReadOnlyList<SourceRecord>> ParseAsync(
        Stream fileStream,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate the input stream.
        ArgumentNullException.ThrowIfNull(fileStream);

        if (!fileStream.CanRead)
        {
            throw new InvalidDataException(
                "The input file stream is not readable.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        var records = new List<SourceRecord>();

        // 2. Configure CSV parsing.
        var configuration = new CsvConfiguration(
            CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            Delimiter = ",",
            IgnoreBlankLines = true,
            DetectColumnCountChanges = true,
            TrimOptions = TrimOptions.None,
            ExceptionMessagesContainRawData = false
        };

        // 3. Initialize the stream reader.
        // Keep the original stream open.
        using var reader = new StreamReader(
            fileStream,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: true,
            bufferSize: 1024,
            leaveOpen: true);

        using var csv = new CsvReader(reader, configuration);

        try
        {
            // 4. Read the header row.
            if (!await csv.ReadAsync())
            {
                throw new InvalidDataException(
                    "The CSV file is empty.");
            }

            csv.ReadHeader();

            var headers = csv.HeaderRecord;

            if (headers == null || headers.Length == 0)
            {
                throw new InvalidDataException(
                    "The CSV file does not contain valid headers.");
            }

            // 5. Validate column names.
            var uniqueHeaders = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

            foreach (var header in headers)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (string.IsNullOrWhiteSpace(header))
                {
                    throw new InvalidDataException(
                        "The CSV file contains an empty column header.");
                }

                if (!uniqueHeaders.Add(header.Trim()))
                {
                    throw new InvalidDataException(
                        "The CSV file contains duplicate column headers.");
                }
            }

            // Header is logical record number 1.
            int rowNumber = 1;

            // 6. Read each data record.
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!await csv.ReadAsync())
                {
                    break;
                }

                rowNumber++;

                var sourceRecord = new SourceRecord
                {
                    RowNumber = rowNumber
                };

                // 7. Populate dynamic fields.
                for (int columnIndex = 0;
                     columnIndex < headers.Length;
                     columnIndex++)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    string columnName = headers[columnIndex].Trim();

                    string columnValue =
                        csv.GetField(columnIndex) ?? string.Empty;

                    sourceRecord.Fields.Add(
                        columnName,
                        columnValue);
                }

                records.Add(sourceRecord);
            }

            cancellationToken.ThrowIfCancellationRequested();

            // 8. Reject files containing only headers.
            if (records.Count == 0)
            {
                throw new InvalidDataException(
                    "The CSV file does not contain any data records.");
            }

            // 9. Return parsed source records.
            return records.AsReadOnly();
        }
        catch (CsvHelperException)
        {
            throw new InvalidDataException(
                $"Invalid CSV structure near source line " +
                $"{csv.Parser.RawRow}.");
        }
    }
}