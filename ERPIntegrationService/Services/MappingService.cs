using System.Globalization;
using ERPIntegrationService.Interfaces;
using ERPIntegrationService.Models;

namespace ERPIntegrationService.Services;

public class MappingService : IMappingService
{
    public IReadOnlyList<StandardERPRecord> Map(
        IReadOnlyList<SourceRecord> sourceRecords,
        MappingProfile profile,
        string entity,
        string scenario,
        string period,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate input parameters.
        ArgumentNullException.ThrowIfNull(sourceRecords);
        ArgumentNullException.ThrowIfNull(profile);

        ArgumentException.ThrowIfNullOrWhiteSpace(entity);
        ArgumentException.ThrowIfNullOrWhiteSpace(scenario);
        ArgumentException.ThrowIfNullOrWhiteSpace(period);

        cancellationToken.ThrowIfCancellationRequested();

        if (sourceRecords.Count == 0)
        {
            throw new InvalidDataException(
                "No source records available for mapping.");
        }

        // 2. Get the configured amount culture.
        var amountCulture = CultureInfo.GetCultureInfo(
            profile.AmountCulture);

        var standardRecords = new List<StandardERPRecord>(
            sourceRecords.Count);

        // 3. Process each source record.
        foreach (var sourceRecord in sourceRecords)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // 4. Resolve and verify the source entity.
            string sourceEntity = GetRequiredValue(
                sourceRecord, profile, "Entity");

            ValidateRequestValue(
                sourceRecord, "Entity", sourceEntity, entity);

            // 5. Resolve period and scenario.
            string resolvedPeriod = ResolveRequestValue(
                sourceRecord, profile, "Period", period);

            string resolvedScenario = ResolveRequestValue(
                sourceRecord, profile, "Scenario", scenario);

            // 6. Parse the financial amount.
            string rawAmount = GetRequiredValue(
                sourceRecord, profile, "Amount");

            if (!decimal.TryParse(
                rawAmount,
                NumberStyles.Number,
                amountCulture,
                out decimal amount))
            {
                throw new InvalidDataException(
                    $"Row {sourceRecord.RowNumber}: " +
                    "Invalid financial amount.");
            }

            // 7. Create the standardized ERP record.
            var standardRecord = new StandardERPRecord
            {
                SourceID = GetRequiredValue(
                    sourceRecord, profile, "SourceID"),

                Entity = sourceEntity,

                Account = GetRequiredValue(
                    sourceRecord, profile, "Account"),

                Period = resolvedPeriod,

                Scenario = resolvedScenario,

                Currency = GetRequiredValue(
                    sourceRecord, profile, "Currency"),

                Department = GetRequiredValue(
                    sourceRecord, profile, "Department"),

                IC = ResolveIC(sourceRecord, profile),

                Amount = amount
            };

            // 8. Add the standardized record.
            standardRecords.Add(standardRecord);
        }

        cancellationToken.ThrowIfCancellationRequested();

        return standardRecords.AsReadOnly();
    }

    // Retrieve a mandatory mapped source value.
    private static string GetRequiredValue(
        SourceRecord sourceRecord,
        MappingProfile profile,
        string standardField)
    {
        if (!profile.ColumnMappings.TryGetValue(
            standardField, out string? sourceColumn)
            || string.IsNullOrWhiteSpace(sourceColumn))
        {
            throw new InvalidDataException(
                $"Missing mapping for '{standardField}'.");
        }

        string? value = sourceRecord.GetValue(sourceColumn);

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidDataException(
                $"Row {sourceRecord.RowNumber}: " +
                $"Required source column '{sourceColumn}' " +
                "is missing or empty.");
        }

        return value;
    }

    // Resolve Period or Scenario using source or request.
    private static string ResolveRequestValue(
        SourceRecord sourceRecord,
        MappingProfile profile,
        string standardField,
        string requestValue)
    {
        // If an explicit source mapping exists,
        // the source value must be available and valid.
        if (profile.ColumnMappings.ContainsKey(standardField))
        {
            string sourceValue = GetRequiredValue(
                sourceRecord, profile, standardField);

            ValidateRequestValue(
                sourceRecord,
                standardField,
                sourceValue,
                requestValue);

            return sourceValue;
        }

        // Check the configured default, when available.
        if (profile.DefaultValues.TryGetValue(
            standardField, out string? defaultValue)
            && !string.IsNullOrWhiteSpace(defaultValue))
        {
            ValidateRequestValue(
                sourceRecord,
                standardField,
                defaultValue,
                requestValue);
        }

        return requestValue;
    }

    // Resolve optional intercompany information.
    private static string ResolveIC(
        SourceRecord sourceRecord,
        MappingProfile profile)
    {
        if (profile.ColumnMappings.TryGetValue(
            "IC", out string? sourceColumn))
        {
            if (string.IsNullOrWhiteSpace(sourceColumn))
            {
                throw new InvalidDataException(
                    "The IC column mapping is invalid.");
            }

            string? sourceValue =
                sourceRecord.GetValue(sourceColumn);

            if (!string.IsNullOrWhiteSpace(sourceValue))
            {
                return sourceValue;
            }
        }

        if (profile.DefaultValues.TryGetValue(
            "IC", out string? defaultValue)
            && !string.IsNullOrWhiteSpace(defaultValue))
        {
            return defaultValue;
        }

        throw new InvalidDataException(
            $"Row {sourceRecord.RowNumber}: " +
            "IC value and configured default are missing.");
    }

    // Prevent conflicting source and request values.
    private static void ValidateRequestValue(
        SourceRecord sourceRecord,
        string standardField,
        string sourceValue,
        string requestValue)
    {
        if (!string.Equals(
            sourceValue,
            requestValue,
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                $"Row {sourceRecord.RowNumber}: " +
                $"{standardField} does not match " +
                "the conversion request.");
        }
    }
}