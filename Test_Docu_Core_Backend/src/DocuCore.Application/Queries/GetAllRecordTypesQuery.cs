using DocuCore.Application.DTOs;
using MediatR;

namespace DocuCore.Application.Queries;

public sealed record GetAllRecordTypesQuery : IRequest<List<RecordTypeDto>>;
