using DocuCore.Application.Commands;
using DocuCore.Application.DTOs;
using DocuCore.Application.Mappings;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using MediatR;

namespace DocuCore.Application.Handlers;

public sealed class EvolveRecordTypeHandler(
    IRecordTypeRepository recordTypeRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<EvolveRecordTypeCommand, RecordTypeDto>
{
    public async Task<RecordTypeDto> Handle(EvolveRecordTypeCommand request, CancellationToken cancellationToken)
    {
        var recordType = await recordTypeRepository.GetByIdWithVersionsAsync(request.RecordTypeId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(RecordType), request.RecordTypeId);

        int nextVersionNumber = recordType.GetNextVersionNumber();

        var fields = request.Fields.Select(f =>
        {
            var field = FieldDefinition.Create(
                Guid.Empty,
                f.FieldKey,
                f.Name,
                f.Label,
                Enum.Parse<FieldType>(f.DataType, ignoreCase: true),
                f.IsRequired,
                f.DisplayOrder,
                f.DefaultValue,
                f.ValidationPattern);

            if (f.Options is not null)
            {
                foreach (var opt in f.Options)
                {
                    field.AddOption(opt.Value, opt.DisplayOrder);
                }
            }

            return field;
        }).ToList();

        var newVersion = recordType.AddVersion(nextVersionNumber, fields);

        recordTypeRepository.TrackNewVersion(newVersion);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var result = await recordTypeRepository.GetByIdWithVersionsAsync(recordType.Id, cancellationToken);
        return RecordTypeMapper.ToDto(result!);
    }
}
