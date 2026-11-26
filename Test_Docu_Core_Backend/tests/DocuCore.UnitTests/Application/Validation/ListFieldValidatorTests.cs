using DocuCore.Application.Validation;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using FluentAssertions;

namespace DocuCore.UnitTests.Application.Validation;

public sealed class ListFieldValidatorTests
{
    private readonly ListFieldValidator _validator = new();

    private static FieldDefinition CreateListField(bool required, out Guid validOptionId)
    {
        var field = FieldDefinition.Create(Guid.NewGuid(), "department", "Department", "Department", FieldType.List, required, 1);
        var option = field.AddOption("IT", 1);
        field.AddOption("HR", 2);
        validOptionId = option.Id;
        return field;
    }

    [Fact]
    public void Required_WithValidOption_ShouldPass()
    {
        var field = CreateListField(true, out var validId);
        var errors = _validator.Validate(field, new FieldValueRawInput("department", null, null, null, validId));
        errors.Should().BeEmpty();
    }

    [Fact]
    public void Required_WithNull_ShouldFail()
    {
        var field = CreateListField(true, out _);
        var errors = _validator.Validate(field, null);
        errors.Should().ContainSingle().Which.Should().Contain("required");
    }

    [Fact]
    public void Required_WithNullOptionId_ShouldFail()
    {
        var field = CreateListField(true, out _);
        var errors = _validator.Validate(field, new FieldValueRawInput("department", null, null, null, null));
        errors.Should().ContainSingle().Which.Should().Contain("required");
    }

    [Fact]
    public void Required_WithInvalidOptionId_ShouldFail()
    {
        var field = CreateListField(true, out _);
        var errors = _validator.Validate(field, new FieldValueRawInput("department", null, null, null, Guid.NewGuid()));
        errors.Should().ContainSingle().Which.Should().Contain("invalid option");
    }

    [Fact]
    public void Optional_WithNull_ShouldPass()
    {
        var field = CreateListField(false, out _);
        var errors = _validator.Validate(field, null);
        errors.Should().BeEmpty();
    }

    [Fact]
    public void Optional_WithNullOptionId_ShouldPass()
    {
        var field = CreateListField(false, out _);
        var errors = _validator.Validate(field, new FieldValueRawInput("department", null, null, null, null));
        errors.Should().BeEmpty();
    }

    [Fact]
    public void Optional_WithInvalidOptionId_ShouldFail()
    {
        var field = CreateListField(false, out _);
        var errors = _validator.Validate(field, new FieldValueRawInput("department", null, null, null, Guid.NewGuid()));
        errors.Should().ContainSingle().Which.Should().Contain("invalid option");
    }
}
