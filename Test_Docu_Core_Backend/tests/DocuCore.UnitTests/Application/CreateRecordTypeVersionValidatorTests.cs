using DocuCore.Application.Commands;
using DocuCore.Application.Validators;
using FluentAssertions;
using FluentValidation.TestHelper;

namespace DocuCore.UnitTests.Application;

public sealed class CreateRecordTypeVersionValidatorTests
{
    private readonly CreateRecordTypeVersionValidator _validator = new();

    private static CreateRecordTypeVersionCommand ValidCommand(Guid? recordTypeId = null) => new(
        recordTypeId ?? Guid.NewGuid(),
        [new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, null)],
        "Test change");

    [Fact]
    public void Valid_ShouldHaveNoErrors()
    {
        var result = _validator.TestValidate(ValidCommand());
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void EmptyRecordTypeId_ShouldFail()
    {
        var result = _validator.TestValidate(ValidCommand(Guid.Empty));
        result.ShouldHaveValidationErrorFor(x => x.RecordTypeId);
    }

    [Fact]
    public void EmptyFields_ShouldFail()
    {
        var command = new CreateRecordTypeVersionCommand(Guid.NewGuid(), [], null);
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Fields);
    }

    [Fact]
    public void TooManyFields_ShouldFail()
    {
        var fields = Enumerable.Range(1, 51)
            .Select(i => new CreateFieldDefinitionDto($"field_{i}", $"Field{i}", $"Field {i}", "Text", false, i, null, null, null))
            .ToList();
        var command = new CreateRecordTypeVersionCommand(Guid.NewGuid(), fields, null);

        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Fields);
    }

    [Fact]
    public void DuplicateFieldKeys_ShouldFail()
    {
        var command = new CreateRecordTypeVersionCommand(Guid.NewGuid(), [
            new CreateFieldDefinitionDto("name", "Name1", "Name 1", "Text", true, 1, null, null, null),
            new CreateFieldDefinitionDto("name", "Name2", "Name 2", "Text", true, 2, null, null, null)
        ], null);

        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Fields)
            .WithErrorMessage("Duplicate field keys are not allowed.");
    }

    [Fact]
    public void InvalidDataType_ShouldFail()
    {
        var command = new CreateRecordTypeVersionCommand(Guid.NewGuid(), [
            new CreateFieldDefinitionDto("name", "Name", "Name", "InvalidType", true, 1, null, null, null)
        ], null);

        var result = _validator.TestValidate(command);
        result.ShouldHaveAnyValidationError();
    }

    [Fact]
    public void InvalidFieldKey_ShouldFail()
    {
        var command = new CreateRecordTypeVersionCommand(Guid.NewGuid(), [
            new CreateFieldDefinitionDto("INVALID_KEY", "Name", "Name", "Text", true, 1, null, null, null)
        ], null);

        var result = _validator.TestValidate(command);
        result.ShouldHaveAnyValidationError();
    }

    [Fact]
    public void ListFieldWithoutOptions_ShouldFail()
    {
        var command = new CreateRecordTypeVersionCommand(Guid.NewGuid(), [
            new CreateFieldDefinitionDto("dept", "Department", "Department", "List", true, 1, null, null, null)
        ], null);

        var result = _validator.TestValidate(command);
        result.ShouldHaveAnyValidationError();
    }

    [Fact]
    public void ListFieldWithOptions_ShouldPass()
    {
        var command = new CreateRecordTypeVersionCommand(Guid.NewGuid(), [
            new CreateFieldDefinitionDto("dept", "Department", "Department", "List", true, 1, null, null, [
                new FieldOptionInputDto("IT", 1),
                new FieldOptionInputDto("HR", 2)
            ])
        ], null);

        var result = _validator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void ChangeDescriptionTooLong_ShouldFail()
    {
        var command = new CreateRecordTypeVersionCommand(
            Guid.NewGuid(),
            [new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, null)],
            new string('x', 2001));

        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.ChangeDescription);
    }

    [Fact]
    public void NonListFieldWithOptions_ShouldFail()
    {
        var command = new CreateRecordTypeVersionCommand(Guid.NewGuid(), [
            new CreateFieldDefinitionDto("name", "Name", "Name", "Text", true, 1, null, null, [
                new FieldOptionInputDto("Option1", 1)
            ])
        ], null);

        var result = _validator.TestValidate(command);
        result.ShouldHaveAnyValidationError();
    }
}
