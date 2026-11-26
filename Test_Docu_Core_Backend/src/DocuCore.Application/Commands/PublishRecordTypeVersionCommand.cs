using DocuCore.Application.DTOs;
using MediatR;

namespace DocuCore.Application.Commands;

public sealed record PublishRecordTypeVersionCommand(
    Guid RecordTypeId,
    int VersionNumber) : IRequest<PublishVersionResultDto>;
