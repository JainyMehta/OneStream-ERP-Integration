namespace ERPIntegrationService.Models;

public class ConversionResult
{
    public string BatchId { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = "text/csv";

    public byte[] FileContent { get; set; } = Array.Empty<byte>();

    public int SourceRecordCount { get; set; }

    public int ConvertedRecordCount { get; set; }
}