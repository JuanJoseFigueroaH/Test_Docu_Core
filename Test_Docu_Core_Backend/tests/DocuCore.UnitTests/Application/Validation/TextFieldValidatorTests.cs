using DocuCore.Application.Validation;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using FluentAssertions;

namespace DocuCore.UnitTests.Application.Validation;

public sealed class TextFieldValidatorTests
{
    private readonly TextFieldValidator _validator = new();

    private static FieldDefinition CreateField(bool required, string? pattern = null)
        => FieldDefinition.Create(Guid.NewGuid(), "name", "Name", "Name", FieldType.Text, required, 1, validationPattern: pattern);

    [Fact]
    public void Required_WithValue_ShouldPass()
    {
        var errors = _validator.Validate(CreateField(true), new FieldValueRawInput("name", "John", null, null, null));
        errors.Should().BeEmpty();
    }

    [Fact]
    public void Required_WithNull_ShouldFail()
    {
        var errors = _validator.Validate(CreateField(true), null);
        errors.Should().ContainSingle().Which.Should().Contain("required");
    }

    [Fact]
    public void Required_WithEmpty_ShouldFail()
    {
        var errors = _validator.Validate(CreateField(true), new FieldValueRawInput("name", "", null, null, null));
        errors.Should().ContainSingle().Which.Should().Contain("required");
    }

    [Fact]
    public void Required_WithWhitespace_ShouldFail()
    {
        var errors = _validator.Validate(CreateField(true), new FieldValueRawInput("name", "   ", null, null, null));
        errors.Should().ContainSingle().Which.Should().Contain("required");
    }

    [Fact]
    public void Optional_WithNull_ShouldPass()
    {
        var errors = _validator.Validate(CreateField(false), null);
        errors.Should().BeEmpty();
    }

    [Fact]
    public void Optional_WithEmpty_ShouldPass()
    {
        var errors = _validator.Validate(CreateField(false), new FieldValueRawInput("name", "", null, null, null));
        errors.Should().BeEmpty();
    }

    [Theory]
    [InlineData("ABC", "^[A-Z]{3}$", true)]
    [InlineData("abc", "^[A-Z]{3}$", false)]
    [InlineData("123", "^\\d+$", true)]
    [InlineData("abc", "^\\d+$", false)]
    [InlineData("test@email.com", "^[^@]+@[^@]+$", true)]
    public void Pattern_ShouldValidateCorrectly(string value, string pattern, bool shouldPass)
    {
        var errors = _validator.Validate(CreateField(true, pattern), new FieldValueRawInput("name", value, null, null, null));
        if (shouldPass)
            errors.Should().BeEmpty();
        else
            errors.Should().ContainSingle().Which.Should().Contain("pattern");
    }
}
