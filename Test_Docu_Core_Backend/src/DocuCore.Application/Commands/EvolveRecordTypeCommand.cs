using DocuCore.Application.DTOs;
using MediatR;

namespace DocuCore.Application.Commands;

public sealed record EvolveRecordTypeCommand(
    Guid RecordTypeId,
    List<CreateFieldDefinitionDto> Fields) : IRequest<RecordTypeDto>;
