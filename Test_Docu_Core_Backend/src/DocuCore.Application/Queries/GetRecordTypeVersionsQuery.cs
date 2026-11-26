using DocuCore.Application.DTOs;
using MediatR;

namespace DocuCore.Application.Queries;

public sealed record GetRecordTypeVersionsQuery(Guid RecordTypeId) : IRequest<List<RecordTypeVersionDto>>;
