using DocuCore.Application.Constants;
using DocuCore.Application.DTOs;
using DocuCore.Application.Mappings;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Queries;
using MediatR;

namespace DocuCore.Application.Handlers;

public sealed class GetRecordTypeByIdHandler(
    IRecordTypeRepository recordTypeRepository,
    ICacheService cacheService) : IRequestHandler<GetRecordTypeByIdQuery, RecordTypeDto?>
{
    public async Task<RecordTypeDto?> Handle(GetRecordTypeByIdQuery request, CancellationToken cancellationToken)
    {
        string cacheKey = CacheKeys.RecordType(request.Id);

        var cached = await cacheService.GetAsync<RecordTypeDto>(cacheKey, cancellationToken);
        if (cached is not null)
            return cached;

        var recordType = await recordTypeRepository.GetByIdWithVersionsAsync(request.Id, cancellationToken);
        if (recordType is null)
            return null;

        var dto = RecordTypeMapper.ToDto(recordType);
        await cacheService.SetAsync(cacheKey, dto, TimeSpan.FromMinutes(60), cancellationToken);
        return dto;
    }
}
