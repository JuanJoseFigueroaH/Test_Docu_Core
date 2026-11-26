namespace DocuCore.Application.DTOs;

public sealed record RecordDto(
    Guid Id,
    string Code,
    int SequenceNumber,
    string Title,
    string Status,
    RecordTypeInfoDto RecordType,
    RecordVersionInfoDto Version,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    List<RecordFieldValueDto> FieldValues,
    List<DocumentDto> Documents);

public sealed record RecordTypeInfoDto(
    Guid Id,
    string Name,
    string Prefix);

public sealed record RecordVersionInfoDto(
    Guid Id,
    int VersionNumber);

public sealed record RecordFieldValueDto(
    Guid FieldDefinitionId,
    string FieldKey,
    string FieldLabel,
    string DataType,
    string? TextValue,
    decimal? NumberValue,
    DateTime? DateValue,
    Guid? OptionId,
    string? OptionValue);

public sealed record RecordSummaryDto(
    Guid Id,
    string Code,
    int SequenceNumber,
    string Title,
    string Status,
    string RecordTypeName,
    string Prefix,
    DateTime CreatedAtUtc);
