using DocuCore.Application.DTOs;
using MediatR;

namespace DocuCore.Application.Commands;

public sealed record CreateRecordTypeVersionCommand(
    Guid RecordTypeId,
    List<CreateFieldDefinitionDto> Fields,
    string? ChangeDescription) : IRequest<RecordTypeVersionDto>;
