using DocuCore.Application.Constants;
using DocuCore.Application.DTOs;
using DocuCore.Application.Mappings;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Queries;
using DocuCore.Domain.Exceptions;
using MediatR;

namespace DocuCore.Application.Handlers;

public sealed class GetRecordTypeVersionsHandler(
    IRecordTypeRepository recordTypeRepository,
    ICacheService cacheService) : IRequestHandler<GetRecordTypeVersionsQuery, List<RecordTypeVersionDto>>
{
    public async Task<List<RecordTypeVersionDto>> Handle(GetRecordTypeVersionsQuery request, CancellationToken cancellationToken)
    {
        string cacheKey = CacheKeys.RecordTypeVersions(request.RecordTypeId);

        return await cacheService.GetOrSetAsync(
            cacheKey,
            async ct =>
            {
                var recordType = await recordTypeRepository.GetByIdWithVersionsAsync(request.RecordTypeId, ct)
                    ?? throw new EntityNotFoundException(nameof(Domain.Entities.RecordType), request.RecordTypeId);

                return recordType.Versions
                    .OrderByDescending(v => v.VersionNumber)
                    .Select(RecordTypeMapper.ToVersionDto)
                    .ToList();
            },
            TimeSpan.FromMinutes(60),
            cancellationToken);
    }
}
