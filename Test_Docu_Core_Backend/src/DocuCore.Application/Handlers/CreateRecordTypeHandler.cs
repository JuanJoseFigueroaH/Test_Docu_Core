using DocuCore.Application.Commands;
using DocuCore.Application.Constants;
using DocuCore.Application.DTOs;
using DocuCore.Application.Mappings;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using MediatR;

namespace DocuCore.Application.Handlers;

public sealed class CreateRecordTypeHandler(
    IRecordTypeRepository recordTypeRepository,
    IUnitOfWork unitOfWork,
    ICacheService cacheService) : IRequestHandler<CreateRecordTypeCommand, RecordTypeDto>
{
    public async Task<RecordTypeDto> Handle(CreateRecordTypeCommand request, CancellationToken cancellationToken)
    {
        if (await recordTypeRepository.ExistsByPrefixAsync(request.Prefix, cancellationToken))
            throw new BusinessRuleViolationException($"A record type with prefix '{request.Prefix.Trim().ToUpperInvariant()}' already exists.");

        if (await recordTypeRepository.ExistsByNameAsync(request.Name, cancellationToken))
            throw new BusinessRuleViolationException($"A record type with name '{request.Name.Trim()}' already exists.");

        var recordType = RecordType.Create(request.Name, request.Prefix, request.Description);

        var fields = request.Fields.Select(f =>
        {
            if (!Enum.TryParse<FieldType>(f.DataType, ignoreCase: true, out var dataType))
                throw new BusinessRuleViolationException($"Invalid data type '{f.DataType}'. Allowed: Text, Number, Date, Boolean, List.");

            var field = FieldDefinition.Create(
                Guid.Empty,
                f.FieldKey,
                f.Name,
                f.Label,
                dataType,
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

        recordType.AddVersion(1, fields);

        recordType.InitializeCounter();

        await recordTypeRepository.AddAsync(recordType, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await cacheService.RemoveAsync(CacheKeys.RecordTypeList(), cancellationToken);

        var result = await recordTypeRepository.GetByIdWithVersionsAsync(recordType.Id, cancellationToken);
        return RecordTypeMapper.ToDto(result!);
    }
}
