using System.Globalization;
using DocuCore.Domain.Entities;

namespace DocuCore.Application.Validation;

public sealed class ListFieldValidator : IFieldValidator
{
    public IReadOnlyList<string> Validate(FieldDefinition definition, FieldValueRawInput? input)
    {
        var errors = new List<string>();
        Guid? optionId = input?.OptionId;

        if (definition.IsRequired && !optionId.HasValue)
        {
            errors.Add(string.Format(CultureInfo.InvariantCulture,
                "Field '{0}' is required.", definition.Label));
            return errors;
        }

        if (!optionId.HasValue)
            return errors;

        bool optionExists = definition.Options.Any(o => o.Id == optionId.Value && o.IsActive);
        if (!optionExists)
        {
            errors.Add(string.Format(CultureInfo.InvariantCulture,
                "Field '{0}' has an invalid option selected. The option does not exist or is inactive.",
                definition.Label));
        }

        return errors;
    }
}
