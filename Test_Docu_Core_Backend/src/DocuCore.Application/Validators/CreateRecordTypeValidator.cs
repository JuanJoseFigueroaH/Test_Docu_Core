using DocuCore.Application.Commands;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Rules;
using FluentValidation;

namespace DocuCore.Application.Validators;

public sealed class CreateRecordTypeValidator : AbstractValidator<CreateRecordTypeCommand>
{
    private static readonly string[] AllowedDataTypes = Enum.GetNames<FieldType>();

    public CreateRecordTypeValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required.")
            .MaximumLength(DomainConstants.MaxNameLength)
                .WithMessage($"Name cannot exceed {DomainConstants.MaxNameLength} characters.");

        RuleFor(x => x.Prefix)
            .NotEmpty().WithMessage("Prefix is required.")
            .MinimumLength(DomainConstants.MinPrefixLength)
                .WithMessage($"Prefix must be at least {DomainConstants.MinPrefixLength} characters.")
            .MaximumLength(DomainConstants.MaxPrefixLength)
                .WithMessage($"Prefix cannot exceed {DomainConstants.MaxPrefixLength} characters.")
            .Matches("^[A-Za-z][A-Za-z0-9]*$")
                .WithMessage("Prefix must start with a letter and contain only alphanumeric characters.");

        RuleFor(x => x.Description)
            .MaximumLength(DomainConstants.MaxDescriptionLength)
                .WithMessage($"Description cannot exceed {DomainConstants.MaxDescriptionLength} characters.")
            .When(x => x.Description is not null);

        RuleFor(x => x.Fields)
            .NotEmpty().WithMessage("At least one field is required.")
            .Must(f => f.Count <= DomainConstants.MaxFieldsPerVersion)
                .WithMessage($"Cannot have more than {DomainConstants.MaxFieldsPerVersion} fields.")
            .Must(HaveUniqueFieldKeys).WithMessage("Duplicate field keys are not allowed.")
            .Must(HaveUniqueFieldNames).WithMessage("Duplicate field names are not allowed.");

        RuleForEach(x => x.Fields).ChildRules(field =>
        {
            field.RuleFor(f => f.FieldKey)
                .NotEmpty().WithMessage("Field key is required.")
                .MaximumLength(DomainConstants.MaxFieldKeyLength)
                    .WithMessage($"Field key cannot exceed {DomainConstants.MaxFieldKeyLength} characters.")
                .Matches("^[a-z][a-z0-9_]*$")
                    .WithMessage("Field key must start with a lowercase letter and contain only lowercase letters, digits, and underscores.");

            field.RuleFor(f => f.Name)
                .NotEmpty().WithMessage("Field name is required.")
                .MaximumLength(DomainConstants.MaxFieldNameLength)
                    .WithMessage($"Field name cannot exceed {DomainConstants.MaxFieldNameLength} characters.");

            field.RuleFor(f => f.Label)
                .NotEmpty().WithMessage("Field label is required.")
                .MaximumLength(DomainConstants.MaxFieldLabelLength)
                    .WithMessage($"Field label cannot exceed {DomainConstants.MaxFieldLabelLength} characters.");

            field.RuleFor(f => f.DataType)
                .NotEmpty().WithMessage("Field data type is required.")
                .Must(BeValidDataType)
                    .WithMessage(f => $"Invalid data type '{f.DataType}'. Allowed values: {string.Join(", ", AllowedDataTypes)}.");

            field.RuleFor(f => f.DisplayOrder)
                .GreaterThan(0).WithMessage("Display order must be positive.");

            field.RuleFor(f => f.DefaultValue)
                .MaximumLength(DomainConstants.MaxDefaultValueLength)
                    .WithMessage($"Default value cannot exceed {DomainConstants.MaxDefaultValueLength} characters.")
                .When(f => f.DefaultValue is not null);

            field.RuleFor(f => f.ValidationPattern)
                .MaximumLength(DomainConstants.MaxValidationPatternLength)
                    .WithMessage($"Validation pattern cannot exceed {DomainConstants.MaxValidationPatternLength} characters.")
                .When(f => f.ValidationPattern is not null);

            field.RuleFor(f => f.Options)
                .NotEmpty().WithMessage("List fields must have at least one option.")
                .When(f => IsListType(f.DataType));

            field.RuleFor(f => f.Options)
                .Must(o => o is null || o.Count == 0)
                    .WithMessage("Only List fields can have options.")
                .When(f => !IsListType(f.DataType));

            field.RuleFor(f => f.Options)
                .Must(HaveUniqueOptionValues).WithMessage("Duplicate option values are not allowed.")
                .Must(o => o!.Count <= DomainConstants.MaxOptionsPerField)
                    .WithMessage($"Cannot have more than {DomainConstants.MaxOptionsPerField} options per field.")
                .When(f => f.Options is not null && f.Options.Count > 0);

            field.RuleForEach(f => f.Options).ChildRules(option =>
            {
                option.RuleFor(o => o.Value)
                    .NotEmpty().WithMessage("Option value is required.")
                    .MaximumLength(DomainConstants.MaxOptionValueLength)
                        .WithMessage($"Option value cannot exceed {DomainConstants.MaxOptionValueLength} characters.");

                option.RuleFor(o => o.DisplayOrder)
                    .GreaterThan(0).WithMessage("Option display order must be positive.");
            }).When(f => f.Options is not null);
        });
    }

    private static bool BeValidDataType(string dataType) =>
        Enum.TryParse<FieldType>(dataType, ignoreCase: true, out _);

    private static bool IsListType(string dataType) =>
        string.Equals(dataType, nameof(FieldType.List), StringComparison.OrdinalIgnoreCase);

    private static bool HaveUniqueFieldKeys(List<CreateFieldDefinitionDto> fields) =>
        fields.Select(f => f.FieldKey?.ToLowerInvariant()).Distinct().Count() == fields.Count;

    private static bool HaveUniqueFieldNames(List<CreateFieldDefinitionDto> fields) =>
        fields.Select(f => f.Name?.ToLowerInvariant()).Distinct().Count() == fields.Count;

    private static bool HaveUniqueOptionValues(List<FieldOptionInputDto>? options) =>
        options is null || options.Select(o => o.Value?.ToLowerInvariant()).Distinct().Count() == options.Count;
}
