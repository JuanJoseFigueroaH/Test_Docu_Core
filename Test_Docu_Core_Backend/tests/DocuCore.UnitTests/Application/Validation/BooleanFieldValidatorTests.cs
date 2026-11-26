using DocuCore.Application.Validation;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using FluentAssertions;

namespace DocuCore.UnitTests.Application.Validation;

public sealed class BooleanFieldValidatorTests
{
    private readonly BooleanFieldValidator _validator = new();

    private static FieldDefinition CreateField(bool required)
        => FieldDefinition.Create(Guid.NewGuid(), "is_active", "IsActive", "Is Active", FieldType.Boolean, required, 1);

    [Theory]
    [InlineData("true")]
    [InlineData("false")]
    [InlineData("True")]
    [InlineData("False")]
    [InlineData("TRUE")]
    [InlineData("FALSE")]
    public void Required_WithValidBoolean_ShouldPass(string value)
    {
        var errors = _validator.Validate(CreateField(true),
            new FieldValueRawInput("is_active", value, null, null, null));
        errors.Should().BeEmpty();
    }

    [Fact]
    public void Required_WithNull_ShouldFail()
    {
        var errors = _validator.Validate(CreateField(true), null);
        errors.Should().ContainSingle().Which.Should().Contain("required");
    }

    [Fact]
    public void Required_WithNullText_ShouldFail()
    {
        var errors = _validator.Validate(CreateField(true),
            new FieldValueRawInput("is_active", null, null, null, null));
        errors.Should().ContainSingle().Which.Should().Contain("required");
    }

    [Theory]
    [InlineData("yes")]
    [InlineData("no")]
    [InlineData("1")]
    [InlineData("0")]
    [InlineData("invalid")]
    public void Required_WithInvalidBoolean_ShouldFail(string value)
    {
        var errors = _validator.Validate(CreateField(true),
            new FieldValueRawInput("is_active", value, null, null, null));
        errors.Should().ContainSingle().Which.Should().Contain("boolean");
    }

    [Fact]
    public void Optional_WithNull_ShouldPass()
    {
        var errors = _validator.Validate(CreateField(false), null);
        errors.Should().BeEmpty();
    }

    [Fact]
    public void Optional_WithNullText_ShouldPass()
    {
        var errors = _validator.Validate(CreateField(false),
            new FieldValueRawInput("is_active", null, null, null, null));
        errors.Should().BeEmpty();
    }
}
