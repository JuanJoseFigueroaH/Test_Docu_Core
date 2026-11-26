using DocuCore.Application.Commands;
using DocuCore.Application.DTOs;
using DocuCore.Application.Mappings;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Validation;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using FluentValidation;
using FluentValidation.Results;
using MediatR;

namespace DocuCore.Application.Handlers;

public sealed class CreateRecordHandler(
    IRecordTypeRepository recordTypeRepository,
    IRecordRepository recordRepository,
    ITransactionalRecordCreator transactionalRecordCreator,
    FieldValidatorFactory fieldValidatorFactory) : IRequestHandler<CreateRecordCommand, RecordDto>
{
    public async Task<RecordDto> Handle(CreateRecordCommand request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            var existingRecordId = await transactionalRecordCreator
                .GetExistingRecordIdForIdempotencyKeyAsync(request.IdempotencyKey, cancellationToken);

            if (existingRecordId.HasValue)
            {
                var existingRecord = await recordRepository.GetByIdWithDetailsAsync(existingRecordId.Value, cancellationToken)
                    ?? throw new EntityNotFoundException(nameof(Record), existingRecordId.Value);

                var existingRecordType = await recordTypeRepository.GetByIdWithVersionsAsync(request.RecordTypeId, cancellationToken)
                    ?? throw new EntityNotFoundException(nameof(RecordType), request.RecordTypeId);

                var existingVersion = existingRecordType.Versions
                    .FirstOrDefault(v => v.Id == existingRecord.RecordTypeVersionId)
                    ?? existingRecordType.GetCurrentVersion()!;

                return RecordMapper.ToDto(existingRecord, existingRecordType, existingVersion);
            }
        }

        var recordType = await recordTypeRepository.GetByIdWithVersionsAsync(request.RecordTypeId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(RecordType), request.RecordTypeId);

        if (!recordType.IsActive)
            throw new BusinessRuleViolationException("Cannot create records for an inactive record type.");

        var currentVersion = recordType.GetCurrentVersion()
            ?? throw new BusinessRuleViolationException("Record type has no active version.");

        var duplicateKeys = request.FieldValues
            .GroupBy(fv => fv.FieldKey, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        if (duplicateKeys.Count > 0)
        {
            var failures = duplicateKeys.Select(k =>
                new ValidationFailure(k, $"Duplicate field '{k}' in input.")).ToList();
            throw new ValidationException(failures);
        }

        var inputMap = request.FieldValues.ToDictionary(
            fv => fv.FieldKey,
            fv => new FieldValueRawInput(fv.FieldKey, fv.TextValue, fv.NumberValue, fv.DateValue, fv.OptionId),
            StringComparer.OrdinalIgnoreCase);

        var validationErrors = fieldValidatorFactory.ValidateAll(currentVersion, inputMap);
        if (validationErrors.Count > 0)
        {
            var failures = validationErrors.SelectMany(kvp =>
                kvp.Value.Select(msg => new ValidationFailure(kvp.Key, msg))).ToList();
            throw new ValidationException(failures);
        }

        var record = Record.CreatePending(currentVersion.Id, request.Title);

        var activeFields = currentVersion.FieldDefinitions.Where(f => !f.IsDeleted).ToList();
        var fieldValues = new List<RecordFieldValue>();

        foreach (var fieldDef in activeFields)
        {
            if (!inputMap.TryGetValue(fieldDef.FieldKey, out var input))
            {
                if (!string.IsNullOrWhiteSpace(fieldDef.DefaultValue))
                {
                    var defaultFv = CreateFieldValueFromDefault(record.Id, fieldDef);
                    if (defaultFv is not null) fieldValues.Add(defaultFv);
                }
                continue;
            }

            var fv = fieldDef.DataType switch
            {
                FieldType.Text => RecordFieldValue.CreateText(record.Id, fieldDef.Id, input.TextValue),
                FieldType.Number => RecordFieldValue.CreateNumber(record.Id, fieldDef.Id, input.NumberValue),
                FieldType.Date => RecordFieldValue.CreateDate(record.Id, fieldDef.Id, input.DateValue),
                FieldType.Boolean => RecordFieldValue.CreateBoolean(record.Id, fieldDef.Id,
                    ParseBoolean(input.TextValue)),
                FieldType.List => RecordFieldValue.CreateList(record.Id, fieldDef.Id, input.OptionId),
                _ => throw new BusinessRuleViolationException($"Unsupported field type: {fieldDef.DataType}")
            };

            fieldValues.Add(fv);
        }

        await transactionalRecordCreator.CreateRecordAtomicallyAsync(
            record, fieldValues, recordType.Id, recordType.Prefix,
            request.IdempotencyKey, cancellationToken);

        var freshRecord = await recordRepository.GetByIdWithDetailsAsync(record.Id, cancellationToken);
        return RecordMapper.ToDto(freshRecord!, recordType, currentVersion);
    }

    private static bool? ParseBoolean(string? textValue)
    {
        if (textValue is null) return null;
        if (string.Equals(textValue, "true", StringComparison.OrdinalIgnoreCase)) return true;
        if (string.Equals(textValue, "false", StringComparison.OrdinalIgnoreCase)) return false;
        return null;
    }

    private static RecordFieldValue? CreateFieldValueFromDefault(Guid recordId, FieldDefinition fieldDef)
    {
        string defaultValue = fieldDef.DefaultValue!;
        return fieldDef.DataType switch
        {
            FieldType.Text => RecordFieldValue.CreateText(recordId, fieldDef.Id, defaultValue),
            FieldType.Number when decimal.TryParse(defaultValue, System.Globalization.CultureInfo.InvariantCulture, out var num)
                => RecordFieldValue.CreateNumber(recordId, fieldDef.Id, num),
            FieldType.Date when DateTime.TryParse(defaultValue, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var dt)
                => RecordFieldValue.CreateDate(recordId, fieldDef.Id, dt),
            FieldType.Boolean when bool.TryParse(defaultValue, out var b)
                => RecordFieldValue.CreateBoolean(recordId, fieldDef.Id, b),
            _ => null
        };
    }
}
