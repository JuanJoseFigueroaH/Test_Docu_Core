using DocuCore.Application.DTOs;
using DocuCore.Application.Mappings;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Queries;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Exceptions;
using MediatR;

namespace DocuCore.Application.Handlers;

public sealed class GetRecordTypeVersionHistoryHandler(
    IRecordTypeRepository recordTypeRepository) : IRequestHandler<GetRecordTypeVersionHistoryQuery, List<VersionHistoryDto>>
{
    public async Task<List<VersionHistoryDto>> Handle(GetRecordTypeVersionHistoryQuery request, CancellationToken cancellationToken)
    {
        var recordType = await recordTypeRepository.GetByIdWithVersionsAsync(request.RecordTypeId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(RecordType), request.RecordTypeId);

        var recordCounts = await recordTypeRepository.CountRecordsByRecordTypeIdAsync(request.RecordTypeId, cancellationToken);

        return recordType.Versions
            .OrderByDescending(v => v.VersionNumber)
            .Select(v =>
            {
                recordCounts.TryGetValue(v.Id, out int count);
                return new VersionHistoryDto(
                    v.Id,
                    v.VersionNumber,
                    v.Status.ToString(),
                    v.CreatedAtUtc,
                    v.PublishedAtUtc,
                    v.ChangeDescription,
                    count,
                    v.FieldDefinitions.OrderBy(f => f.DisplayOrder).Select(RecordTypeMapper.ToFieldDto).ToList());
            })
            .ToList();
    }
}
