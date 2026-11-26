using DocuCore.Application.Constants;
using DocuCore.Application.DTOs;
using DocuCore.Application.Mappings;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Queries;
using DocuCore.Domain.Exceptions;
using MediatR;

namespace DocuCore.Application.Handlers;

public sealed class GetRecordTypeVersionByIdHandler(
    IRecordTypeRepository recordTypeRepository,
    ICacheService cacheService) : IRequestHandler<GetRecordTypeVersionByIdQuery, RecordTypeVersionDto?>
{
    public async Task<RecordTypeVersionDto?> Handle(GetRecordTypeVersionByIdQuery request, CancellationToken cancellationToken)
    {
        string cacheKey = CacheKeys.RecordTypeVersion(request.RecordTypeId, request.VersionNumber);

        var cached = await cacheService.GetAsync<RecordTypeVersionDto>(cacheKey, cancellationToken);
        if (cached is not null)
            return cached;

        var recordType = await recordTypeRepository.GetByIdWithVersionsAsync(request.RecordTypeId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Domain.Entities.RecordType), request.RecordTypeId);

        var version = recordType.Versions.FirstOrDefault(v => v.VersionNumber == request.VersionNumber);
        if (version is null)
            return null;

        var dto = RecordTypeMapper.ToVersionDto(version);
        await cacheService.SetAsync(cacheKey, dto, TimeSpan.FromHours(24), cancellationToken);
        return dto;
    }
}
