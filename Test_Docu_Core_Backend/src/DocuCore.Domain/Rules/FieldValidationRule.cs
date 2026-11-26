using System.Text.RegularExpressions;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;

namespace DocuCore.Domain.Rules;

public static class FieldValidationRule
{
    public static void ValidateText(FieldDefinition definition, string? value)
    {
        ValidateRequired(definition, value is not null);

        if (value is null) return;

        if (!string.IsNullOrWhiteSpace(definition.ValidationPattern) &&
            !Regex.IsMatch(value, definition.ValidationPattern))
        {
            throw new BusinessRuleViolationException(
                $"Field '{definition.Label}' does not match the required pattern.");
        }
    }

    public static void ValidateNumber(FieldDefinition definition, decimal? value)
    {
        ValidateRequired(definition, value.HasValue);
    }

    public static void ValidateDate(FieldDefinition definition, DateTime? value)
    {
        ValidateRequired(definition, value.HasValue);
    }

    public static void ValidateBoolean(FieldDefinition definition, bool? value)
    {
        ValidateRequired(definition, value.HasValue);
    }

    public static void ValidateList(FieldDefinition definition, Guid? optionId)
    {
        ValidateRequired(definition, optionId.HasValue);

        if (optionId.HasValue && !definition.Options.Any(o => o.Id == optionId.Value && o.IsActive))
        {
            throw new BusinessRuleViolationException(
                $"Field '{definition.Label}' has an invalid option selected.");
        }
    }

    private static void ValidateRequired(FieldDefinition definition, bool hasValue)
    {
        if (definition.IsRequired && !hasValue)
            throw new BusinessRuleViolationException(
                $"Field '{definition.Label}' is required.");
    }
}
