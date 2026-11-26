using System.Globalization;
using System.Text.RegularExpressions;
using DocuCore.Domain.Entities;

namespace DocuCore.Application.Validation;

public sealed class TextFieldValidator : IFieldValidator
{
    public IReadOnlyList<string> Validate(FieldDefinition definition, FieldValueRawInput? input)
    {
        var errors = new List<string>();
        string? value = input?.TextValue;

        if (definition.IsRequired && string.IsNullOrWhiteSpace(value))
        {
            errors.Add(string.Format(CultureInfo.InvariantCulture,
                "Field '{0}' is required.", definition.Label));
            return errors;
        }

        if (string.IsNullOrWhiteSpace(value))
            return errors;

        if (!string.IsNullOrWhiteSpace(definition.ValidationPattern))
        {
            try
            {
                if (!Regex.IsMatch(value, definition.ValidationPattern, RegexOptions.None, TimeSpan.FromSeconds(1)))
                {
                    errors.Add(string.Format(CultureInfo.InvariantCulture,
                        "Field '{0}' does not match the required pattern.", definition.Label));
                }
            }
            catch (RegexMatchTimeoutException)
            {
                errors.Add(string.Format(CultureInfo.InvariantCulture,
                    "Field '{0}' validation pattern timed out.", definition.Label));
            }
        }

        return errors;
    }
}
