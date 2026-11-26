using DocuCore.Application.Commands;
using DocuCore.Application.Constants;
using DocuCore.Application.DTOs;
using DocuCore.Application.Mappings;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Exceptions;
using MediatR;

namespace DocuCore.Application.Handlers;

public sealed class PublishRecordTypeVersionHandler(
    IRecordTypeRepository recordTypeRepository,
    IUnitOfWork unitOfWork,
    ICacheService cacheService) : IRequestHandler<PublishRecordTypeVersionCommand, PublishVersionResultDto>
{
    public async Task<PublishVersionResultDto> Handle(PublishRecordTypeVersionCommand request, CancellationToken cancellationToken)
    {
        var recordType = await recordTypeRepository.GetByIdWithVersionsAsync(request.RecordTypeId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(RecordType), request.RecordTypeId);

        var currentPublished = recordType.GetCurrentVersion();
        int? supersededVersionNumber = currentPublished?.VersionNumber;

        var publishedVersion = recordType.PublishVersion(request.VersionNumber);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        await InvalidateCacheAsync(request.RecordTypeId, cancellationToken);

        return new PublishVersionResultDto(
            recordType.Id,
            publishedVersion.VersionNumber,
            supersededVersionNumber,
            publishedVersion.PublishedAtUtc!.Value,
            RecordTypeMapper.ToVersionDto(publishedVersion));
    }

    private async Task InvalidateCacheAsync(Guid recordTypeId, CancellationToken cancellationToken)
    {
        await cacheService.RemoveAsync(CacheKeys.RecordType(recordTypeId), cancellationToken);
        await cacheService.RemoveByPrefixAsync(CacheKeys.RecordTypeAllKeysPrefix(recordTypeId), cancellationToken);
        await cacheService.RemoveAsync(CacheKeys.RecordTypeList(), cancellationToken);
    }
}
