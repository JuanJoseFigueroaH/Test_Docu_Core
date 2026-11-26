using DocuCore.Application.DTOs;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;

namespace DocuCore.Application.Services;

public static class VersionComparisonService
{
    public static VersionComparisonDto Compare(RecordTypeVersion fromVersion, RecordTypeVersion toVersion)
    {
        var changes = new List<VersionChangeDto>();

        var fromFields = fromVersion.FieldDefinitions
            .Where(f => !f.IsDeleted)
            .ToDictionary(f => f.FieldKey, StringComparer.OrdinalIgnoreCase);

        var toFields = toVersion.FieldDefinitions
            .Where(f => !f.IsDeleted)
            .ToDictionary(f => f.FieldKey, StringComparer.OrdinalIgnoreCase);

        foreach (var (key, fromField) in fromFields)
        {
            if (!toFields.ContainsKey(key))
            {
                changes.Add(new VersionChangeDto(
                    key,
                    VersionChangeType.FieldRemoved.ToString(),
                    IsBreaking: true,
                    $"Field '{fromField.Label}' ({fromField.DataType}) removed. Historical values preserved.",
                    FromValue: $"{fromField.DataType}, Required={fromField.IsRequired}",
                    ToValue: null));
            }
        }

        foreach (var (key, toField) in toFields)
        {
            if (!fromFields.TryGetValue(key, out var fromField))
            {
                bool isBreaking = toField.IsRequired;
                changes.Add(new VersionChangeDto(
                    key,
                    VersionChangeType.FieldAdded.ToString(),
                    IsBreaking: isBreaking,
                    isBreaking
                        ? $"Required field '{toField.Label}' ({toField.DataType}) added. Existing records will not have this field."
                        : $"Optional field '{toField.Label}' ({toField.DataType}) added.",
                    FromValue: null,
                    ToValue: $"{toField.DataType}, Required={toField.IsRequired}"));
                continue;
            }

            CompareField(fromField, toField, changes);
        }

        bool hasBreaking = changes.Any(c => c.IsBreaking);

        return new VersionComparisonDto(
            fromVersion.VersionNumber,
            toVersion.VersionNumber,
            hasBreaking,
            changes,
            Impact: new VersionImpactSummaryDto(0, 0, 0, string.Empty));
    }

    private static void CompareField(
        FieldDefinition fromField,
        FieldDefinition toField,
        List<VersionChangeDto> changes)
    {
        string key = fromField.FieldKey;

        if (fromField.DataType != toField.DataType)
        {
            changes.Add(new VersionChangeDto(
                key,
                VersionChangeType.FieldTypeChanged.ToString(),
                IsBreaking: true,
                $"Field '{key}' type changed from {fromField.DataType} to {toField.DataType}. " +
                "Historical values of the original type are preserved and remain queryable within their version context. " +
                "Cross-version search on this field may return type-incompatible results.",
                FromValue: fromField.DataType.ToString(),
                ToValue: toField.DataType.ToString()));
        }

        if (!fromField.IsRequired && toField.IsRequired)
        {
            changes.Add(new VersionChangeDto(
                key,
                VersionChangeType.FieldMadeRequired.ToString(),
                IsBreaking: true,
                $"Field '{key}' changed from optional to required. Existing records may not have this value.",
                FromValue: "Optional",
                ToValue: "Required"));
        }
        else if (fromField.IsRequired && !toField.IsRequired)
        {
            changes.Add(new VersionChangeDto(
                key,
                VersionChangeType.FieldMadeOptional.ToString(),
                IsBreaking: false,
                $"Field '{key}' changed from required to optional.",
                FromValue: "Required",
                ToValue: "Optional"));
        }

        if (!string.Equals(fromField.Label, toField.Label, StringComparison.Ordinal) ||
            fromField.DisplayOrder != toField.DisplayOrder)
        {
            changes.Add(new VersionChangeDto(
                key,
                VersionChangeType.FieldMetadataChanged.ToString(),
                IsBreaking: false,
                $"Field '{key}' metadata updated (label or display order).",
                FromValue: $"Label='{fromField.Label}', Order={fromField.DisplayOrder}",
                ToValue: $"Label='{toField.Label}', Order={toField.DisplayOrder}"));
        }

        if (!string.Equals(fromField.DefaultValue, toField.DefaultValue, StringComparison.Ordinal))
        {
            changes.Add(new VersionChangeDto(
                key,
                VersionChangeType.DefaultValueChanged.ToString(),
                IsBreaking: false,
                $"Field '{key}' default value changed.",
                FromValue: fromField.DefaultValue,
                ToValue: toField.DefaultValue));
        }

        if (!string.Equals(fromField.ValidationPattern, toField.ValidationPattern, StringComparison.Ordinal))
        {
            changes.Add(new VersionChangeDto(
                key,
                VersionChangeType.ValidationPatternChanged.ToString(),
                IsBreaking: true,
                $"Field '{key}' validation pattern changed. New records must match new pattern.",
                FromValue: fromField.ValidationPattern,
                ToValue: toField.ValidationPattern));
        }

        if (fromField.DataType == FieldType.List && toField.DataType == FieldType.List)
        {
            CompareOptions(key, fromField, toField, changes);
        }
    }

    private static void CompareOptions(
        string fieldKey,
        FieldDefinition fromField,
        FieldDefinition toField,
        List<VersionChangeDto> changes)
    {
        var fromOptions = fromField.Options
            .Where(o => o.IsActive)
            .Select(o => o.Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var toOptions = toField.Options
            .Where(o => o.IsActive)
            .Select(o => o.Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var addedOptions = toOptions.Except(fromOptions, StringComparer.OrdinalIgnoreCase).ToList();
        var removedOptions = fromOptions.Except(toOptions, StringComparer.OrdinalIgnoreCase).ToList();

        if (addedOptions.Count > 0)
        {
            changes.Add(new VersionChangeDto(
                fieldKey,
                VersionChangeType.OptionAdded.ToString(),
                IsBreaking: false,
                $"Options added to field '{fieldKey}': {string.Join(", ", addedOptions)}.",
                FromValue: null,
                ToValue: string.Join(", ", addedOptions)));
        }

        if (removedOptions.Count > 0)
        {
            changes.Add(new VersionChangeDto(
                fieldKey,
                VersionChangeType.OptionRemoved.ToString(),
                IsBreaking: true,
                $"Options removed from field '{fieldKey}': {string.Join(", ", removedOptions)}. " +
                "Historical records referencing removed options retain their values.",
                FromValue: string.Join(", ", removedOptions),
                ToValue: null));
        }
    }
}
