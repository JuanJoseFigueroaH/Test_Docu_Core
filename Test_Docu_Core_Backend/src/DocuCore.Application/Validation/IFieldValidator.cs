using DocuCore.Domain.Entities;

namespace DocuCore.Application.Validation;

public interface IFieldValidator
{
    IReadOnlyList<string> Validate(FieldDefinition definition, FieldValueRawInput? input);
}

public sealed record FieldValueRawInput(
    string FieldKey,
    string? TextValue,
    decimal? NumberValue,
    DateTime? DateValue,
    Guid? OptionId);
