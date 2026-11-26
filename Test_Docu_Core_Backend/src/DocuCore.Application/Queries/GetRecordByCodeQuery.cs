using DocuCore.Application.DTOs;
using MediatR;

namespace DocuCore.Application.Queries;

public sealed record GetRecordByCodeQuery(string Code) : IRequest<RecordDto?>;
