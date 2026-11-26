using DocuCore.Application.DTOs;
using DocuCore.Application.Mappings;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Queries;
using MediatR;

namespace DocuCore.Application.Handlers;

public sealed class GetRecordByIdHandler(
    IRecordRepository recordRepository,
    IRecordTypeRepository recordTypeRepository) : IRequestHandler<GetRecordByIdQuery, RecordDto?>
{
    public async Task<RecordDto?> Handle(GetRecordByIdQuery request, CancellationToken cancellationToken)
    {
        var record = await recordRepository.GetByIdWithDetailsAsync(request.Id, cancellationToken);
        if (record is null) return null;

        var recordType = await recordTypeRepository.GetByVersionIdAsync(record.RecordTypeVersionId, cancellationToken);
        if (recordType is null) return null;

        var version = recordType.Versions.FirstOrDefault(v => v.Id == record.RecordTypeVersionId);
        if (version is null) return null;

        return RecordMapper.ToDto(record, recordType, version);
    }
}
