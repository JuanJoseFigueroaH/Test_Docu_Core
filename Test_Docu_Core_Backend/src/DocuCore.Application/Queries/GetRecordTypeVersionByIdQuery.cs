using DocuCore.Application.DTOs;
using MediatR;

namespace DocuCore.Application.Queries;

public sealed record GetRecordTypeVersionByIdQuery(Guid RecordTypeId, int VersionNumber) : IRequest<RecordTypeVersionDto?>;
