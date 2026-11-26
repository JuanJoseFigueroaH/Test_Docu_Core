using DocuCore.Application.DTOs;
using MediatR;

namespace DocuCore.Application.Queries;

public sealed record GetRecordTypeByIdQuery(Guid Id) : IRequest<RecordTypeDto?>;
