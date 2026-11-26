using System.Globalization;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;

namespace DocuCore.Application.Validation;

public sealed class FieldValidatorFactory
{
    private readonly Dictionary<FieldType, IFieldValidator> _validators;

    public FieldValidatorFactory(IEnumerable<KeyedFieldValidator> keyed)
    {
        _validators = keyed.ToDictionary(k => k.FieldType, k => k.Validator);
    }

    public IFieldValidator GetValidator(FieldType fieldType)
    {
        if (_validators.TryGetValue(fieldType, out var validator))
            return validator;

        throw new BusinessRuleViolationException(
            string.Format(CultureInfo.InvariantCulture,
                "No validator registered for field type '{0}'.", fieldType));
    }

    public Dictionary<string, string[]> ValidateAll(
        RecordTypeVersion version,
        IReadOnlyDictionary<string, FieldValueRawInput> inputsByFieldKey)
    {
        var allErrors = new Dictionary<string, string[]>();
        var activeFields = version.FieldDefinitions.Where(f => !f.IsDeleted).ToList();

        foreach (var key in inputsByFieldKey.Keys)
        {
            if (!activeFields.Any(f => string.Equals(f.FieldKey, key, StringComparison.OrdinalIgnoreCase)))
            {
                allErrors[key] = [string.Format(CultureInfo.InvariantCulture,
                    "Unknown field '{0}'. This field does not exist in the current configuration.", key)];
            }
        }

        var duplicateKeys = inputsByFieldKey.Keys
            .GroupBy(k => k, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();
        foreach (var dupKey in duplicateKeys)
        {
            allErrors[dupKey] = [string.Format(CultureInfo.InvariantCulture,
                "Duplicate field '{0}' in input.", dupKey)];
        }

        foreach (var fieldDef in activeFields)
        {
            inputsByFieldKey.TryGetValue(fieldDef.FieldKey, out var input);
            var validator = GetValidator(fieldDef.DataType);
            var errors = validator.Validate(fieldDef, input);
            if (errors.Count > 0)
            {
                allErrors[fieldDef.FieldKey] = errors.ToArray();
            }
        }

        return allErrors;
    }
}

public sealed record KeyedFieldValidator(FieldType FieldType, IFieldValidator Validator);
