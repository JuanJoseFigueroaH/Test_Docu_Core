using DocuCore.Application.DTOs;
using DocuCore.Domain.Entities;

namespace DocuCore.Application.Mappings;

public static class RecordTypeMapper
{
    public static RecordTypeDto ToDto(RecordType entity)
    {
        return new RecordTypeDto(
            entity.Id,
            entity.Name,
            entity.Prefix,
            entity.Description,
            entity.IsActive,
            entity.CurrentVersionId,
            entity.CreatedAtUtc,
            entity.UpdatedAtUtc,
            entity.Versions.Select(ToVersionDto).OrderByDescending(v => v.VersionNumber).ToList());
    }

    public static RecordTypeVersionDto ToVersionDto(RecordTypeVersion entity)
    {
        return new RecordTypeVersionDto(
            entity.Id,
            entity.VersionNumber,
            entity.IsActive,
            entity.Status.ToString(),
            entity.CreatedAtUtc,
            entity.PublishedAtUtc,
            entity.ChangeDescription,
            entity.FieldDefinitions
                .OrderBy(f => f.DisplayOrder)
                .Select(ToFieldDto)
                .ToList());
    }

    public static FieldDefinitionDto ToFieldDto(FieldDefinition entity)
    {
        return new FieldDefinitionDto(
            entity.Id,
            entity.FieldKey,
            entity.Name,
            entity.Label,
            entity.DataType.ToString(),
            entity.IsRequired,
            entity.DisplayOrder,
            entity.DefaultValue,
            entity.ValidationPattern,
            entity.IsDeleted,
            entity.Options.Select(o => new FieldOptionDto(o.Id, o.Value, o.DisplayOrder, o.IsActive)).ToList());
    }
}
