using DocuCore.Application.Validation;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using FluentAssertions;

namespace DocuCore.UnitTests.Application.Validation;

public sealed class NumberFieldValidatorTests
{
    private readonly NumberFieldValidator _validator = new();

    private static FieldDefinition CreateField(bool required)
        => FieldDefinition.Create(Guid.NewGuid(), "amount", "Amount", "Amount", FieldType.Number, required, 1);

    [Fact]
    public void Required_WithValue_ShouldPass()
    {
        var errors = _validator.Validate(CreateField(true), new FieldValueRawInput("amount", null, 100.50m, null, null));
        errors.Should().BeEmpty();
    }

    [Fact]
    public void Required_WithNull_ShouldFail()
    {
        var errors = _validator.Validate(CreateField(true), null);
        errors.Should().ContainSingle().Which.Should().Contain("required");
    }

    [Fact]
    public void Required_WithNullNumber_ShouldFail()
    {
        var errors = _validator.Validate(CreateField(true), new FieldValueRawInput("amount", null, null, null, null));
        errors.Should().ContainSingle().Which.Should().Contain("required");
    }

    [Fact]
    public void Optional_WithNull_ShouldPass()
    {
        var errors = _validator.Validate(CreateField(false), null);
        errors.Should().BeEmpty();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(-1)]
    [InlineData(999999999999)] // 12 integer digits - max allowed
    public void ValidPrecision_ShouldPass(double value)
    {
        var errors = _validator.Validate(CreateField(true), new FieldValueRawInput("amount", null, (decimal)value, null, null));
        errors.Should().BeEmpty();
    }

    [Fact]
    public void ExcessiveIntegerDigits_ShouldFail()
    {
        var errors = _validator.Validate(CreateField(true), new FieldValueRawInput("amount", null, 1234567890123m, null, null));
        errors.Should().ContainSingle().Which.Should().Contain("precision");
    }

    [Fact]
    public void ExcessiveDecimalDigits_ShouldFail()
    {
        var errors = _validator.Validate(CreateField(true), new FieldValueRawInput("amount", null, 1.1234567m, null, null));
        errors.Should().ContainSingle().Which.Should().Contain("scale");
    }

    [Fact]
    public void ValidDecimalDigits_ShouldPass()
    {
        var errors = _validator.Validate(CreateField(true), new FieldValueRawInput("amount", null, 1.123456m, null, null));
        errors.Should().BeEmpty();
    }

    [Fact]
    public void Zero_ShouldPass()
    {
        var errors = _validator.Validate(CreateField(true), new FieldValueRawInput("amount", null, 0m, null, null));
        errors.Should().BeEmpty();
    }

    [Fact]
    public void NegativeNumber_ShouldPass()
    {
        var errors = _validator.Validate(CreateField(true), new FieldValueRawInput("amount", null, -123.45m, null, null));
        errors.Should().BeEmpty();
    }
}
