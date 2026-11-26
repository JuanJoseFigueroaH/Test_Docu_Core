using DocuCore.Application.DTOs;
using MediatR;

namespace DocuCore.Application.Commands;

public sealed record CreateRecordCommand(
    Guid RecordTypeId,
    string Title,
    List<FieldValueInput> FieldValues,
    string? IdempotencyKey = null) : IRequest<RecordDto>;

public sealed record FieldValueInput(
    string FieldKey,
    string? TextValue,
    decimal? NumberValue,
    DateTime? DateValue,
    Guid? OptionId);
