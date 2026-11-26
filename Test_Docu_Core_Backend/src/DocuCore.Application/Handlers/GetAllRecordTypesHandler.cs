using DocuCore.Application.Constants;
using DocuCore.Application.DTOs;
using DocuCore.Application.Mappings;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Queries;
using MediatR;

namespace DocuCore.Application.Handlers;

public sealed class GetAllRecordTypesHandler(
    IRecordTypeRepository recordTypeRepository,
    ICacheService cacheService) : IRequestHandler<GetAllRecordTypesQuery, List<RecordTypeDto>>
{
    public async Task<List<RecordTypeDto>> Handle(GetAllRecordTypesQuery request, CancellationToken cancellationToken)
    {
        string cacheKey = CacheKeys.RecordTypeList();

        return await cacheService.GetOrSetAsync(
            cacheKey,
            async ct =>
            {
                var recordTypes = await recordTypeRepository.GetAllActiveAsync(ct);
                return recordTypes.Select(RecordTypeMapper.ToDto).ToList();
            },
            TimeSpan.FromMinutes(30),
            cancellationToken);
    }
}
