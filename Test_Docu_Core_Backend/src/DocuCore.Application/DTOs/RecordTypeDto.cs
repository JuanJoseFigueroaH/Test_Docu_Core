namespace DocuCore.Application.DTOs;

public sealed record RecordTypeDto(
    Guid Id,
    string Name,
    string Prefix,
    string? Description,
    bool IsActive,
    Guid? CurrentVersionId,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    List<RecordTypeVersionDto> Versions);

public sealed record RecordTypeVersionDto(
    Guid Id,
    int VersionNumber,
    bool IsActive,
    string Status,
    DateTime CreatedAtUtc,
    DateTime? PublishedAtUtc,
    string? ChangeDescription,
    List<FieldDefinitionDto> FieldDefinitions);

public sealed record FieldDefinitionDto(
    Guid Id,
    string FieldKey,
    string Name,
    string Label,
    string DataType,
    bool IsRequired,
    int DisplayOrder,
    string? DefaultValue,
    string? ValidationPattern,
    bool IsDeleted,
    List<FieldOptionDto> Options);

public sealed record FieldOptionDto(
    Guid Id,
    string Value,
    int DisplayOrder,
    bool IsActive);
