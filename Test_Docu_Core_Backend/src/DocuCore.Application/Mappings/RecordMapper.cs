using DocuCore.Application.DTOs;
using DocuCore.Domain.Entities;

namespace DocuCore.Application.Mappings;

public static class RecordMapper
{
    public static RecordDto ToDto(
        Record entity,
        RecordType recordType,
        RecordTypeVersion version)
    {
        var fieldDefMap = version.FieldDefinitions
            .Where(f => !f.IsDeleted)
            .ToDictionary(f => f.Id);

        var fieldValues = entity.FieldValues.Select(fv =>
        {
            fieldDefMap.TryGetValue(fv.FieldDefinitionId, out var fieldDef);
            string? optionValue = null;
            if (fv.OptionId.HasValue && fieldDef is not null)
            {
                optionValue = fieldDef.Options
                    .FirstOrDefault(o => o.Id == fv.OptionId.Value)?.Value;
            }

            return new RecordFieldValueDto(
                fv.FieldDefinitionId,
                fieldDef?.FieldKey ?? string.Empty,
                fieldDef?.Label ?? string.Empty,
                fieldDef?.DataType.ToString() ?? string.Empty,
                fv.TextValue,
                fv.NumberValue,
                fv.DateValue,
                fv.OptionId,
                optionValue);
        }).ToList();

        return new RecordDto(
            entity.Id,
            entity.Code,
            entity.SequenceNumber,
            entity.Title,
            entity.Status.ToString(),
            new RecordTypeInfoDto(recordType.Id, recordType.Name, recordType.Prefix),
            new RecordVersionInfoDto(version.Id, version.VersionNumber),
            entity.CreatedAtUtc,
            entity.UpdatedAtUtc,
            fieldValues,
            entity.Documents.Select(DocumentMapper.ToDto).ToList());
    }
}
