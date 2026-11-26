using DocuCore.Application.DTOs;
using MediatR;

namespace DocuCore.Application.Commands;

public sealed record CreateRecordTypeCommand(
    string Name,
    string Prefix,
    string? Description,
    List<CreateFieldDefinitionDto> Fields) : IRequest<RecordTypeDto>;

public sealed record CreateFieldDefinitionDto(
    string FieldKey,
    string Name,
    string Label,
    string DataType,
    bool IsRequired,
    int DisplayOrder,
    string? DefaultValue,
    string? ValidationPattern,
    List<FieldOptionInputDto>? Options);

public sealed record FieldOptionInputDto(
    string Value,
    int DisplayOrder);
