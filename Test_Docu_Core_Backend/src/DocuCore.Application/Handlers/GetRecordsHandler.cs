using DocuCore.Application.Common;
using DocuCore.Application.DTOs;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Queries;
using MediatR;

namespace DocuCore.Application.Handlers;

public sealed class GetRecordsHandler(
    IRecordRepository recordRepository) : IRequestHandler<GetRecordsQuery, PagedResult<RecordSummaryDto>>
{
    public async Task<PagedResult<RecordSummaryDto>> Handle(GetRecordsQuery request, CancellationToken cancellationToken)
    {
        return await recordRepository.GetAllAsync(
            request.RecordTypeId,
            request.Status,
            request.SortBy,
            request.SortDescending,
            request.Page,
            request.PageSize,
            cancellationToken);
    }
}
