using DocuCore.Application.Common;
using DocuCore.Application.DTOs;
using MediatR;

namespace DocuCore.Application.Queries;

public sealed record SearchRecordsQuery(
    Guid RecordTypeId,
    List<SearchFilter>? Filters,
    SearchSort? Sort,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<RecordSummaryDto>>;

public sealed record SearchFilter(
    string FieldKey,
    string Operator,
    object? Value,
    object? ValueTo = null);

public sealed record SearchSort(
    string FieldKey,
    string Direction = "asc");
