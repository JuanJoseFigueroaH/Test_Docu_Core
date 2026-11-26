using System.Globalization;
using DocuCore.Domain.Entities;

namespace DocuCore.Application.Validation;

public sealed class NumberFieldValidator : IFieldValidator
{
    private const int MaxIntegerDigits = 12;
    private const int MaxDecimalDigits = 6;

    public IReadOnlyList<string> Validate(FieldDefinition definition, FieldValueRawInput? input)
    {
        var errors = new List<string>();
        decimal? value = input?.NumberValue;

        if (definition.IsRequired && !value.HasValue)
        {
            errors.Add(string.Format(CultureInfo.InvariantCulture,
                "Field '{0}' is required.", definition.Label));
            return errors;
        }

        if (!value.HasValue)
            return errors;

        string formatted = value.Value.ToString(CultureInfo.InvariantCulture);
        string[] parts = formatted.TrimStart('-').Split('.');
        int integerDigits = parts[0].TrimStart('0').Length;
        if (integerDigits == 0) integerDigits = 1; // "0" case
        int decimalDigits = parts.Length > 1 ? parts[1].TrimEnd('0').Length : 0;

        if (integerDigits > MaxIntegerDigits)
        {
            errors.Add(string.Format(CultureInfo.InvariantCulture,
                "Field '{0}' exceeds maximum precision. Maximum {1} integer digits allowed.",
                definition.Label, MaxIntegerDigits));
        }

        if (decimalDigits > MaxDecimalDigits)
        {
            errors.Add(string.Format(CultureInfo.InvariantCulture,
                "Field '{0}' exceeds maximum scale. Maximum {1} decimal digits allowed.",
                definition.Label, MaxDecimalDigits));
        }

        return errors;
    }
}
