using DocuCore.Application.DTOs;
using MediatR;

namespace DocuCore.Application.Queries;

public sealed record GetRecordTypeVersionHistoryQuery(
    Guid RecordTypeId) : IRequest<List<VersionHistoryDto>>;
