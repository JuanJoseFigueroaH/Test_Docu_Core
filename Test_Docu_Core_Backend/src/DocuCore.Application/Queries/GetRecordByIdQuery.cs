using DocuCore.Application.DTOs;
using MediatR;

namespace DocuCore.Application.Queries;

public sealed record GetRecordByIdQuery(Guid Id) : IRequest<RecordDto?>;
