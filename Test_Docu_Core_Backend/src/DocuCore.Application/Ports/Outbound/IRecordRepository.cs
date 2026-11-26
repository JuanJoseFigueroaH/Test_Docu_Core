using DocuCore.Application.Common;
using DocuCore.Application.DTOs;
using DocuCore.Application.Queries;
using DocuCore.Domain.Entities;

namespace DocuCore.Application.Ports.Outbound;

public interface IRecordRepository
{
    Task<Record?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Record?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Record?> GetByCodeWithDetailsAsync(string code, CancellationToken cancellationToken = default);
    Task AddAsync(Record record, CancellationToken cancellationToken = default);
    Task UpdateAsync(Record record, CancellationToken cancellationToken = default);
    Task<PagedResult<RecordSummaryDto>> SearchAsync(RecordSearchCriteria criteria, CancellationToken cancellationToken = default);

    Task<PagedResult<RecordSummaryDto>> AdvancedSearchAsync(SearchRecordsQuery query, CancellationToken cancellationToken = default);

    Task<PagedResult<RecordSummaryDto>> GetAllAsync(
        Guid? recordTypeId,
        string? status,
        string? sortBy,
        bool sortDescending,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<int> GetNextConsecutiveAsync(Guid recordTypeId, CancellationToken cancellationToken = default);
}
