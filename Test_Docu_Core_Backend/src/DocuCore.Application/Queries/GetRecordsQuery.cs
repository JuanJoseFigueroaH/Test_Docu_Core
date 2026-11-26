using DocuCore.Application.Common;
using DocuCore.Application.DTOs;
using MediatR;

namespace DocuCore.Application.Queries;

public sealed record GetRecordsQuery(
    Guid? RecordTypeId,
    string? Status,
    string? SortBy,
    bool SortDescending,
    int Page,
    int PageSize) : IRequest<PagedResult<RecordSummaryDto>>;
