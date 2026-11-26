using System.Globalization;
using DocuCore.Domain.Entities;

namespace DocuCore.Application.Validation;

public sealed class DateFieldValidator : IFieldValidator
{
    public IReadOnlyList<string> Validate(FieldDefinition definition, FieldValueRawInput? input)
    {
        var errors = new List<string>();
        DateTime? value = input?.DateValue;

        if (definition.IsRequired && !value.HasValue)
        {
            errors.Add(string.Format(CultureInfo.InvariantCulture,
                "Field '{0}' is required.", definition.Label));
            return errors;
        }

        if (!value.HasValue)
            return errors;

        if (value.Value < DateTime.MinValue.AddDays(1) || value.Value > DateTime.MaxValue.AddDays(-1))
        {
            errors.Add(string.Format(CultureInfo.InvariantCulture,
                "Field '{0}' has an invalid date value.", definition.Label));
        }

        return errors;
    }
}
