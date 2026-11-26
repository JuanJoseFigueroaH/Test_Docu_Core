using DocuCore.Application.Commands;
using DocuCore.Application.Validators;
using DocuCore.Domain.Rules;
using FluentAssertions;
using FluentValidation.TestHelper;

namespace DocuCore.UnitTests.Application;

public sealed class CreateRecordTypeValidatorTests
{
    private readonly CreateRecordTypeValidator _validator = new();

    private static CreateRecordTypeCommand ValidCommand(
        string name = "Employee History",
        string prefix = "EMP",
        string? description = null,
        List<CreateFieldDefinitionDto>? fields = null)
    {
        fields ??= [new CreateFieldDefinitionDto("employee_name", "EmployeeName", "Employee Name", "Text", true, 1, null, null, null)];
        return new CreateRecordTypeCommand(name, prefix, description, fields);
    }

    [Fact]
    public void Validate_ValidCommand_ShouldHaveNoErrors()
    {
        var result = _validator.TestValidate(ValidCommand());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_ValidCommand_WithListFieldAndOptions_ShouldPass()
    {
        var fields = new List<CreateFieldDefinitionDto>
        {
            new("department", "Department", "Department", "List", true, 1, null, null,
                [new FieldOptionInputDto("IT", 1), new FieldOptionInputDto("HR", 2)])
        };

        var result = _validator.TestValidate(ValidCommand(fields: fields));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_EmptyName_ShouldHaveError()
    {
        var result = _validator.TestValidate(ValidCommand(name: ""));

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Validate_NameExceedingMaxLength_ShouldHaveError()
    {
        string longName = new('A', DomainConstants.MaxNameLength + 1);
        var result = _validator.TestValidate(ValidCommand(name: longName));

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Validate_EmptyPrefix_ShouldHaveError()
    {
        var result = _validator.TestValidate(ValidCommand(prefix: ""));

        result.ShouldHaveValidationErrorFor(x => x.Prefix);
    }

    [Fact]
    public void Validate_PrefixTooShort_ShouldHaveError()
    {
        var result = _validator.TestValidate(ValidCommand(prefix: "A"));

        result.ShouldHaveValidationErrorFor(x => x.Prefix);
    }

    [Fact]
    public void Validate_PrefixTooLong_ShouldHaveError()
    {
        string longPrefix = "A" + new string('B', DomainConstants.MaxPrefixLength);
        var result = _validator.TestValidate(ValidCommand(prefix: longPrefix));

        result.ShouldHaveValidationErrorFor(x => x.Prefix);
    }

    [Fact]
    public void Validate_InvalidPrefixFormat_StartsWithNumber_ShouldHaveError()
    {
        var result = _validator.TestValidate(ValidCommand(prefix: "123"));

        result.ShouldHaveValidationErrorFor(x => x.Prefix);
    }

    [Fact]
    public void Validate_InvalidPrefixFormat_SpecialChars_ShouldHaveError()
    {
        var result = _validator.TestValidate(ValidCommand(prefix: "EM-P"));

        result.ShouldHaveValidationErrorFor(x => x.Prefix);
    }

    [Fact]
    public void Validate_DescriptionExceedingMaxLength_ShouldHaveError()
    {
        string longDesc = new('A', DomainConstants.MaxDescriptionLength + 1);
        var result = _validator.TestValidate(ValidCommand(description: longDesc));

        result.ShouldHaveValidationErrorFor(x => x.Description);
    }

    [Fact]
    public void Validate_EmptyFields_ShouldHaveError()
    {
        var result = _validator.TestValidate(ValidCommand(fields: []));

        result.ShouldHaveValidationErrorFor(x => x.Fields);
    }

    [Fact]
    public void Validate_TooManyFields_ShouldHaveError()
    {
        var fields = Enumerable.Range(1, DomainConstants.MaxFieldsPerVersion + 1)
            .Select(i => new CreateFieldDefinitionDto($"field_{i}", $"Field{i}", $"Field {i}", "Text", false, i, null, null, null))
            .ToList();

        var result = _validator.TestValidate(ValidCommand(fields: fields));

        result.ShouldHaveValidationErrorFor(x => x.Fields);
    }

    [Fact]
    public void Validate_DuplicateFieldKeys_ShouldHaveError()
    {
        var fields = new List<CreateFieldDefinitionDto>
        {
            new("name", "Name1", "Name 1", "Text", true, 1, null, null, null),
            new("name", "Name2", "Name 2", "Text", true, 2, null, null, null)
        };

        var result = _validator.TestValidate(ValidCommand(fields: fields));

        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("Duplicate field keys"));
    }

    [Fact]
    public void Validate_DuplicateFieldNames_ShouldHaveError()
    {
        var fields = new List<CreateFieldDefinitionDto>
        {
            new("key1", "SameName", "Label 1", "Text", true, 1, null, null, null),
            new("key2", "SameName", "Label 2", "Text", true, 2, null, null, null)
        };

        var result = _validator.TestValidate(ValidCommand(fields: fields));

        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("Duplicate field names"));
    }

    [Fact]
    public void Validate_FieldWithEmptyFieldKey_ShouldHaveError()
    {
        var fields = new List<CreateFieldDefinitionDto>
        {
            new("", "Name", "Name", "Text", true, 1, null, null, null)
        };

        var result = _validator.TestValidate(ValidCommand(fields: fields));

        result.Errors.Should().Contain(e => e.ErrorMessage == "Field key is required.");
    }

    [Fact]
    public void Validate_FieldKeyWithUppercase_ShouldHaveError()
    {
        var fields = new List<CreateFieldDefinitionDto>
        {
            new("EmployeeName", "EmployeeName", "Employee Name", "Text", true, 1, null, null, null)
        };

        var result = _validator.TestValidate(ValidCommand(fields: fields));

        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("lowercase"));
    }

    [Fact]
    public void Validate_FieldKeyExceedingMaxLength_ShouldHaveError()
    {
        string longKey = "a" + new string('b', DomainConstants.MaxFieldKeyLength);
        var fields = new List<CreateFieldDefinitionDto>
        {
            new(longKey, "Name", "Label", "Text", true, 1, null, null, null)
        };

        var result = _validator.TestValidate(ValidCommand(fields: fields));

        result.Errors.Should().Contain(e => e.ErrorMessage.Contains($"{DomainConstants.MaxFieldKeyLength}"));
    }

    [Fact]
    public void Validate_FieldWithEmptyName_ShouldHaveError()
    {
        var fields = new List<CreateFieldDefinitionDto>
        {
            new("key", "", "Label", "Text", true, 1, null, null, null)
        };

        var result = _validator.TestValidate(ValidCommand(fields: fields));

        result.Errors.Should().Contain(e => e.ErrorMessage == "Field name is required.");
    }

    [Fact]
    public void Validate_FieldWithEmptyLabel_ShouldHaveError()
    {
        var fields = new List<CreateFieldDefinitionDto>
        {
            new("key", "Name", "", "Text", true, 1, null, null, null)
        };

        var result = _validator.TestValidate(ValidCommand(fields: fields));

        result.Errors.Should().Contain(e => e.ErrorMessage == "Field label is required.");
    }

    [Fact]
    public void Validate_FieldWithEmptyDataType_ShouldHaveError()
    {
        var fields = new List<CreateFieldDefinitionDto>
        {
            new("key", "Name", "Label", "", true, 1, null, null, null)
        };

        var result = _validator.TestValidate(ValidCommand(fields: fields));

        result.Errors.Should().Contain(e => e.ErrorMessage == "Field data type is required.");
    }

    [Fact]
    public void Validate_FieldWithInvalidDataType_ShouldHaveError()
    {
        var fields = new List<CreateFieldDefinitionDto>
        {
            new("key", "Name", "Label", "Invalid", true, 1, null, null, null)
        };

        var result = _validator.TestValidate(ValidCommand(fields: fields));

        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("Invalid data type"));
    }

    [Theory]
    [InlineData("Text")]
    [InlineData("Number")]
    [InlineData("Date")]
    [InlineData("Boolean")]
    [InlineData("List")]
    public void Validate_AllValidDataTypes_ShouldBeAccepted(string dataType)
    {
        List<FieldOptionInputDto>? options = dataType == "List"
            ? [new FieldOptionInputDto("Option1", 1)]
            : null;

        var fields = new List<CreateFieldDefinitionDto>
        {
            new("field_key", "FieldName", "Field Label", dataType, true, 1, null, null, options)
        };

        var result = _validator.TestValidate(ValidCommand(fields: fields));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_FieldWithZeroDisplayOrder_ShouldHaveError()
    {
        var fields = new List<CreateFieldDefinitionDto>
        {
            new("key", "Name", "Label", "Text", true, 0, null, null, null)
        };

        var result = _validator.TestValidate(ValidCommand(fields: fields));

        result.Errors.Should().Contain(e => e.ErrorMessage == "Display order must be positive.");
    }

    [Fact]
    public void Validate_ListFieldWithoutOptions_ShouldHaveError()
    {
        var fields = new List<CreateFieldDefinitionDto>
        {
            new("dept", "Department", "Department", "List", true, 1, null, null, null)
        };

        var result = _validator.TestValidate(ValidCommand(fields: fields));

        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("List fields must have at least one option"));
    }

    [Fact]
    public void Validate_ListFieldWithEmptyOptions_ShouldHaveError()
    {
        var fields = new List<CreateFieldDefinitionDto>
        {
            new("dept", "Department", "Department", "List", true, 1, null, null, [])
        };

        var result = _validator.TestValidate(ValidCommand(fields: fields));

        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("List fields must have at least one option"));
    }

    [Fact]
    public void Validate_NonListFieldWithOptions_ShouldHaveError()
    {
        var fields = new List<CreateFieldDefinitionDto>
        {
            new("name", "Name", "Name", "Text", true, 1, null, null,
                [new FieldOptionInputDto("Option1", 1)])
        };

        var result = _validator.TestValidate(ValidCommand(fields: fields));

        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("Only List fields can have options"));
    }

    [Fact]
    public void Validate_DuplicateOptionValues_ShouldHaveError()
    {
        var fields = new List<CreateFieldDefinitionDto>
        {
            new("dept", "Department", "Department", "List", true, 1, null, null,
                [new FieldOptionInputDto("IT", 1), new FieldOptionInputDto("IT", 2)])
        };

        var result = _validator.TestValidate(ValidCommand(fields: fields));

        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("Duplicate option values"));
    }

    [Fact]
    public void Validate_OptionWithEmptyValue_ShouldHaveError()
    {
        var fields = new List<CreateFieldDefinitionDto>
        {
            new("dept", "Department", "Department", "List", true, 1, null, null,
                [new FieldOptionInputDto("", 1)])
        };

        var result = _validator.TestValidate(ValidCommand(fields: fields));

        result.Errors.Should().Contain(e => e.ErrorMessage == "Option value is required.");
    }

    [Fact]
    public void Validate_OptionWithZeroDisplayOrder_ShouldHaveError()
    {
        var fields = new List<CreateFieldDefinitionDto>
        {
            new("dept", "Department", "Department", "List", true, 1, null, null,
                [new FieldOptionInputDto("IT", 0)])
        };

        var result = _validator.TestValidate(ValidCommand(fields: fields));

        result.Errors.Should().Contain(e => e.ErrorMessage == "Option display order must be positive.");
    }
}
