using DocuCore.Application.DTOs;
using MediatR;

namespace DocuCore.Application.Queries;

public sealed record GetDocumentByIdQuery(Guid RecordId, Guid DocumentId) : IRequest<DocumentDto?>;
