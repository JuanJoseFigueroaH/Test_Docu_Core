using DocuCore.Application.DTOs;
using MediatR;

namespace DocuCore.Application.Queries;

public sealed record GetRecordDocumentsQuery(Guid RecordId) : IRequest<List<DocumentDto>>;
