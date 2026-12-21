using System;
using System.Collections.Generic;

namespace ERPIntegrationService.Models;

public class SourceRecord
{
    // Original record position in the source file.
    public int RowNumber { get; set; }

    // Dynamic ERP source columns and their raw values.
    public Dictionary<string, string> Fields { get; set; }
        = new(StringComparer.OrdinalIgnoreCase);

    // Retrieve a source field value using its column name.
    public string? GetValue(string columnName)
    {
        return Fields.TryGetValue(columnName, out var value)
            ? value
            : null;
    }

    // Check whether a source column exists.
    public bool HasField(string columnName)
    {
        return Fields.ContainsKey(columnName);
    }
}
