using DocuCore.Application.Common;
using DocuCore.Application.DTOs;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Queries;
using MediatR;

namespace DocuCore.Application.Handlers;

public sealed class SearchRecordsHandler(
    IRecordRepository recordRepository) : IRequestHandler<SearchRecordsQuery, PagedResult<RecordSummaryDto>>
{
    public async Task<PagedResult<RecordSummaryDto>> Handle(SearchRecordsQuery request, CancellationToken cancellationToken)
    {
        return await recordRepository.AdvancedSearchAsync(request, cancellationToken);
    }
}
