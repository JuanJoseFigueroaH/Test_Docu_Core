using System.Globalization;
using DocuCore.Domain.Entities;

namespace DocuCore.Application.Validation;

public sealed class BooleanFieldValidator : IFieldValidator
{
    public IReadOnlyList<string> Validate(FieldDefinition definition, FieldValueRawInput? input)
    {
        var errors = new List<string>();
        string? textValue = input?.TextValue;

        bool isValidBoolean = textValue is not null &&
            (string.Equals(textValue, "true", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(textValue, "false", StringComparison.OrdinalIgnoreCase));

        if (textValue is not null && !isValidBoolean)
        {
            errors.Add(string.Format(CultureInfo.InvariantCulture,
                "Field '{0}' must be a valid boolean (true/false).", definition.Label));
            return errors;
        }

        if (definition.IsRequired && !isValidBoolean)
        {
            errors.Add(string.Format(CultureInfo.InvariantCulture,
                "Field '{0}' is required.", definition.Label));
            return errors;
        }

        return errors;
    }
}
